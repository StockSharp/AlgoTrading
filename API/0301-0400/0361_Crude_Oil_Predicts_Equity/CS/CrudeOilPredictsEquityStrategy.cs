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

/// <summary>Crude Oil Predicts Equity strategy.</summary>
public class CrudeOilPredictsEquityStrategy : Strategy
{
	private readonly StrategyParam<string> _pOilSecurityId;
	private readonly StrategyParam<string> _pCashEtfSecurityId;
	private readonly StrategyParam<int> _pLookback;
	private readonly StrategyParam<decimal> _pMinTradeUsd;
	private readonly StrategyParam<DataType> _pCandleType;

	private Security[] _basket = [];
	private readonly Dictionary<Security, (DateTime time, decimal price)> _latest = [];
	private readonly Dictionary<Security, decimal> _targets = [];
	private readonly Dictionary<Security, IChartTradeElement> _tradeLayers = [];
	private readonly List<Order> _pending = [];
	private DateTime _lastBasketTime;
	private int _lastMonth;
	private readonly Queue<decimal> _oilCloses = [];

	/// <summary>Initializes the strategy parameters.</summary>
	public CrudeOilPredictsEquityStrategy()
	{
		_pOilSecurityId = Param(nameof(OilSecurityId), Paths.HistoryDefaultSecurity2);
		_pCashEtfSecurityId = Param(nameof(CashEtfSecurityId), Paths.HistoryDefaultSecurity2);
		_pLookback = Param(nameof(Lookback), 20).SetGreaterThanZero();
		_pMinTradeUsd = Param(nameof(MinTradeUsd), 200m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame());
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

	/// <summary>Oil Security Id.</summary>
	public string OilSecurityId
	{
		get => _pOilSecurityId.Value;
		set => _pOilSecurityId.Value = value;
	}

	/// <summary>Cash Etf Security Id.</summary>
	public string CashEtfSecurityId
	{
		get => _pCashEtfSecurityId.Value;
		set => _pCashEtfSecurityId.Value = value;
	}

	/// <summary>Lookback.</summary>
	public int Lookback
	{
		get => _pLookback.Value;
		set => _pLookback.Value = value;
	}

	/// <summary>Min Trade Usd.</summary>
	public decimal MinTradeUsd
	{
		get => _pMinTradeUsd.Value;
		set => _pMinTradeUsd.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> ResolveInputs().Select(s => (s, CandleType));

	/// <inheritdoc />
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
		_targets.Clear();
		_pending.Clear();
		_lastBasketTime = default;
		_lastMonth = 0;
		_oilCloses.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();

		_basket = ResolveInputs().ToArray();
		if (_basket.Length == 0 || _basket.Any(s => s.VolumeStep is not > 0m || s.MinVolume is not > 0m || s.MaxVolume is not > 0m))
			throw new InvalidOperationException("Configured instruments need positive native volume metadata.");

		if (string.IsNullOrWhiteSpace(OilSecurityId) || string.IsNullOrWhiteSpace(CashEtfSecurityId) || Lookback < 1)
			throw new InvalidOperationException("OilSecurityId, CashEtfSecurityId and a positive Lookback are required.");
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
		}
	}


	private void ProcessBasketCandle(Security security, ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.ClosePrice <= 0m
			|| _latest.TryGetValue(security, out var previous) && previous.time >= candle.OpenTime)
			return;
		_latest[security] = (candle.OpenTime, candle.ClosePrice);
		if (string.Equals(security.Id, OilSecurityId, StringComparison.OrdinalIgnoreCase))
		{
			_oilCloses.Enqueue(candle.ClosePrice);
			if (_oilCloses.Count > Lookback + 1)
				_oilCloses.Dequeue();
		}
		if (_latest.Count != _basket.Length || _latest.Values.Any(row => row.time != candle.OpenTime)
			|| _lastBasketTime >= candle.OpenTime || !IsFormedAndOnlineAndAllowTrading())
			return;
		_lastBasketTime = candle.OpenTime;
		var month = candle.OpenTime.Year * 100 + candle.OpenTime.Month;
		if (_lastMonth != month && SelectTargets(candle.OpenTime))
			_lastMonth = month;
		Reconcile();
	}

	private IEnumerable<Security> ResolveInputs()
	{
		foreach (var id in InputIds().Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase))
			yield return Security is not null && string.Equals(Security.Id, id, StringComparison.OrdinalIgnoreCase)
				? Security : (Connector is null ? null : this.LookupById(id)) ?? new Security { Id = id };
	}

	private decimal Units(Security security, decimal budget)
		=> Math.Floor(Math.Max(0m, budget) / _latest[security].price / security.VolumeStep.Value) * security.VolumeStep.Value;

	private void Reconcile()
	{
		if (ProcessState != ProcessStates.Started || !IsFormedAndOnlineAndAllowTrading()
			|| _pending.Any(order => order.State is not (OrderStates.Done or OrderStates.Failed)))
			return;
		_pending.Clear();
		var changes = new List<(Security security, decimal delta)>();
		foreach (var security in _basket)
		{
			if (!_targets.TryGetValue(security, out var target) || !_latest.TryGetValue(security, out var current))
				continue;
			var position = GetPositionValue(security, Portfolio).GetValueOrDefault();
			var delta = target - position;
			if (delta == 0m || target != 0m && Math.Abs(delta) * current.price < MinTradeUsd)
				continue;
			if (Math.Abs(delta) < security.MinVolume.Value)
				continue;
			changes.Add((security, delta));
		}
		var selling = changes.Any(change => change.delta < 0m);
		var submissions = new List<Order>();
		foreach (var (security, delta) in changes.Where(change => !selling || change.delta < 0m))
		{
			var step = security.VolumeStep.Value;
			var quantity = Math.Floor(Math.Min(Math.Abs(delta), security.MaxVolume.Value) / step) * step;
			if (quantity < security.MinVolume.Value)
				continue;
			var order = new Order
			{
				Security = security, Portfolio = Portfolio, Type = OrderTypes.Market,
				Side = delta > 0m ? Sides.Buy : Sides.Sell, Volume = quantity,
			};
			submissions.Add(order);
		}
		_pending.AddRange(submissions);
		foreach (var order in submissions)
			RegisterOrder(order);
	}

	private IEnumerable<string> InputIds() => Security is null ? [] : [Security.Id, OilSecurityId, CashEtfSecurityId];

	private bool SelectTargets(DateTime time)
	{
		if (_oilCloses.Count < Lookback + 1)
			return false;
		var winner = _oilCloses.Last() > _oilCloses.First() ? Security.Id : CashEtfSecurityId;
		var budget = Math.Max(Portfolio.CurrentValue ?? 0m, 0m);
		foreach (var security in _basket)
			_targets[security] = string.Equals(security.Id, winner, StringComparison.OrdinalIgnoreCase) ? Units(security, budget) : 0m;
		return true;
	}

}
