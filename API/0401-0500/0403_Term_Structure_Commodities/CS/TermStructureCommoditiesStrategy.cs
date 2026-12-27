namespace StockSharp.Samples.Strategies;

using System;

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Charting;
using StockSharp.Messages;
using StockSharp.Configuration;
/// <summary>Term Structure Commodities strategy.</summary>
public class TermStructureCommoditiesStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string[]> _pCurves;
	private readonly StrategyParam<int> _pK;
	private readonly StrategyParam<int> _pRollDays;
	private readonly StrategyParam<decimal> _pCapital;
	private readonly StrategyParam<decimal> _pMinTradeUsd;
	private Security[] _basket = [];
	private readonly Dictionary<Security, (DateTime open, DateTime closed, decimal first, decimal price)> _latest = [];
	private readonly Dictionary<Security, SortedDictionary<DateTime, decimal>> _history = [];
	private readonly Dictionary<Security, decimal> _targets = [];
	private readonly Dictionary<Security, IChartTradeElement> _tradeLayers = [];
	private readonly List<Order> _pending = [];
	private DateTime _lastBasketTime;
	private int _lastPeriod;
	private readonly List<(Security front, Security deferred)> _curves = [];
	/// <summary>Initializes the strategy parameters.</summary>
	public TermStructureCommoditiesStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pCurves = Param<string[]>(nameof(Curves), []).SetDisplay("Curves", "Front|deferred futures ID pairs with native expiration dates", "Strategy");
		_pK = Param(nameof(K), 1).SetDisplay("K", "Number of distinct instruments per ranked side", "Strategy");
		_pRollDays = Param(nameof(RollDays), 5).SetDisplay("Roll Days", "Roll Days", "Strategy");
		_pCapital = Param(nameof(Capital), 10000m).SetDisplay("Capital", "Gross allocation budget in the quote currency", "Strategy");
		_pMinTradeUsd = Param(nameof(MinTradeUsd), 200m).SetDisplay("Min Trade Usd", "Minimum nonzero target adjustment value", "Strategy");
		OwnTradeReceived += (_, trade) =>
		{
			if (_tradeLayers.TryGetValue(trade.Order.Security, out var layer))
			{
				var chart = GetChart();
				var data = chart.CreateData();
				data.Group(trade.Trade.ServerTime).Add(layer, trade);
				chart.Draw(data);
			}
			Reconcile();
		};
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Curves.</summary>
	public string[] Curves { get => _pCurves.Value; set => _pCurves.Value = value; }
	/// <summary>K.</summary>
	public int K { get => _pK.Value; set => _pK.Value = value; }
	/// <summary>Roll Days.</summary>
	public int RollDays { get => _pRollDays.Value; set => _pRollDays.Value = value; }
	/// <summary>Capital.</summary>
	public decimal Capital { get => _pCapital.Value; set => _pCapital.Value = value; }
	/// <summary>Min Trade Usd.</summary>
	public decimal MinTradeUsd { get => _pMinTradeUsd.Value; set => _pMinTradeUsd.Value = value; }

	/// <inheritdoc/>
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => ResolveInputs().Select(s => (s, CandleType));
	/// <inheritdoc/>
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_basket = [];
		_latest.Clear();
		_tradeLayers.Clear();
		_history.Clear();
		_targets.Clear();
		_pending.Clear();
		_lastBasketTime = default;
		_lastPeriod = 0;
		_curves.Clear();
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (Capital <= 0m || MinTradeUsd < 0m)
			throw new InvalidOperationException("A positive budget and a nonnegative minimum trade value are required.");
		_basket = ResolveInputs().ToArray();
		if (_basket.Length == 0 || _basket.Any(s => s.VolumeStep is not > 0m || s.MinVolume is not > 0m || s.MaxVolume is not > 0m))
			throw new InvalidOperationException("Configured instruments need positive native volume metadata.");
		foreach (var security in _basket)
			_history[security] = [];
		if (Curves is null || Curves.Length == 0 || K < 1 || RollDays < 0)
			throw new InvalidOperationException("Curves, a positive K and a nonnegative RollDays are required.");
		var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var curve in Curves)
		{
			var ids = curve?.Split('|').Select(id => id.Trim()).ToArray();
			if (ids is not { Length: 2 } || ids.Any(string.IsNullOrWhiteSpace) || !used.Add(ids[0]) || string.Equals(ids[0], ids[1], StringComparison.OrdinalIgnoreCase))
				throw new InvalidOperationException("Each curve must name a distinct front and a separate deferred instrument.");
			var front = _basket.Single(s => string.Equals(s.Id, ids[0], StringComparison.OrdinalIgnoreCase));
			var deferred = _basket.Single(s => string.Equals(s.Id, ids[1], StringComparison.OrdinalIgnoreCase));
			if (front.ExpiryDate is not DateTime expiry || deferred.ExpiryDate is not DateTime later || later <= expiry)
				throw new InvalidOperationException("Each curve needs ordered native expiration dates.");
			_curves.Add((front, deferred));
		}

		foreach (var security in _basket)
		{
			var candles = SubscribeCandles(CandleType, security: security);
			if (CreateChartArea() is { } area)
			{
				area.Title = security.Id;
				DrawCandles(area, candles);
				_tradeLayers[security] = area.AddTrades();
			}
			candles.Bind(candle => ProcessBasketCandle(security, candle)).Start();
			Subscribe(new Subscription(DataType.Level1, security));
		}
	}

	private void ProcessBasketCandle(Security security, ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.ClosePrice <= 0m || _latest.TryGetValue(security, out var previous) && previous.open >= candle.OpenTime)
			return;
		_latest[security] = (candle.OpenTime, candle.CloseTime, candle.OpenPrice, candle.ClosePrice);
		_history[security][candle.OpenTime.Date] = candle.ClosePrice;
		if (_latest.Count != _basket.Length || _latest.Values.Any(row => row.open != candle.OpenTime) || _lastBasketTime >= candle.OpenTime || !IsFormedAndOnlineAndAllowTrading())
			return;
		_lastBasketTime = candle.OpenTime;
		var cutoff = _latest.Values.Min(row => row.closed);
		foreach (var curve in _curves)
		{
			var target = _targets.GetValueOrDefault(curve.front);
			if (target == 0m)
				continue;
			var isExpiring = candle.OpenTime.Date >= curve.front.ExpiryDate.Value.Date.AddDays(-RollDays);
			var carrySign = Math.Sign(_latest[curve.front].price - _latest[curve.deferred].price);
			if (isExpiring || Math.Sign(target) != carrySign)
			{
				_lastPeriod = 0;
				if (isExpiring)
					_targets[curve.front] = 0m;
			}
		}

		var period = candle.OpenTime.Year * 100 + candle.OpenTime.Month;
		if (_lastPeriod != period && SelectTargets(candle.OpenTime, cutoff))
			_lastPeriod = period;
		Reconcile();
	}

	private IEnumerable<Security> ResolveInputs()
	{
		foreach (var id in InputIds().Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase))
			yield return Security is not null && string.Equals(Security.Id, id, StringComparison.OrdinalIgnoreCase) ? Security : (Connector is null ? null : this.LookupById(id)) ?? new Security
			{
				Id = id
			};
	}

	private decimal Units(Security security, decimal budget) => Math.Floor(Math.Max(0m, budget) / _latest[security].price / security.VolumeStep.Value) * security.VolumeStep.Value;
	private void Reconcile()
	{
		if (ProcessState != ProcessStates.Started || !IsFormedAndOnlineAndAllowTrading() || _pending.Any(order => order.State is not (OrderStates.Done or OrderStates.Failed)))
			return;
		_pending.Clear();
		var changes = new List<(Security security, decimal delta)>();
		foreach (var security in _basket)
		{
			if (!_targets.TryGetValue(security, out var target) || !_latest.TryGetValue(security, out var current))
				continue;
			var delta = target - GetPositionValue(security, Portfolio).GetValueOrDefault();
			if (delta == 0m || target != 0m && Math.Abs(delta) * current.price < MinTradeUsd || Math.Abs(delta) < security.MinVolume.Value)
				continue;
			changes.Add((security, delta));
		}

		var selling = changes.Any(change => change.delta < 0m);
		var submissions = new List<Order>();
		foreach (var (security, delta) in changes.Where(change => !selling || change.delta < 0m))
		{
			var quantity = Math.Floor(Math.Min(Math.Abs(delta), security.MaxVolume.Value) / security.VolumeStep.Value) * security.VolumeStep.Value;
			if (quantity < security.MinVolume.Value)
				continue;
			submissions.Add(new Order { Security = security, Portfolio = Portfolio, Type = OrderTypes.Market, Side = delta > 0m ? Sides.Buy : Sides.Sell, Volume = quantity });
		}

		_pending.AddRange(submissions);
		foreach (var order in submissions)
			RegisterOrder(order);
	}

	private IEnumerable<string> InputIds() => (Curves ?? []).Where(curve => curve is not null).SelectMany(curve => curve.Split('|')).Select(id => id.Trim());
	private bool SelectTargets(DateTime time, DateTime cutoff)
	{
		foreach (var security in _basket)
			_targets[security] = 0m;
		var ranked = _curves.Where(curve => time.Date < curve.front.ExpiryDate.Value.Date.AddDays(-RollDays)).Select(curve => (curve.front, carry: Math.Log((double)(_latest[curve.front].price / _latest[curve.deferred].price)) * 365d / (curve.deferred.ExpiryDate.Value - curve.front.ExpiryDate.Value).TotalDays)).OrderByDescending(row => row.carry).ThenBy(row => row.front.Id, StringComparer.Ordinal).ToArray();
		foreach (var row in ranked.Where(row => row.carry > 0d).Take(K))
			_targets[row.front] = Units(row.front, Capital / (2m * K));
		foreach (var row in ranked.Where(row => row.carry < 0d).Reverse().Take(K))
			_targets[row.front] = -Units(row.front, Capital / (2m * K));
		return true;
	}
}
