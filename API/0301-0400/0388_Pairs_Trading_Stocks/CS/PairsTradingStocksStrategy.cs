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
/// <summary>Pairs Trading Stocks strategy.</summary>
public class PairsTradingStocksStrategy : Strategy
{
	private readonly StrategyParam<string> _pSecurity2Id;
	private readonly StrategyParam<int> _pWindowLength;
	private readonly StrategyParam<decimal> _pEntryThreshold;
	private readonly StrategyParam<decimal> _pExitThreshold;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pStopLoss;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string[]> _pPairs;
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
	private sealed record PairState(Security First, Security Second)
	{
		public Queue<decimal> Ratios { get; } = [];
		public int Cooldown { get; set; }
	}

	private readonly List<PairState> _pairs = [];
	private readonly Dictionary<Security, decimal> _entryPrices = [], _filled = [];
	/// <summary>Initializes the strategy parameters.</summary>
	public PairsTradingStocksStrategy()
	{
		_pSecurity2Id = Param(nameof(Security2Id), Paths.HistoryDefaultSecurity2).SetDisplay("Benchmark Security Id", "Identifier of the benchmark stock", "General");
		_pWindowLength = Param(nameof(WindowLength), 20).SetRange(5, 120).SetDisplay("Window Length", "Lookback period used to estimate the ratio mean and deviation", "Indicators");
		_pEntryThreshold = Param(nameof(EntryThreshold), 1.2m).SetRange(0.2m, 5m).SetDisplay("Entry Threshold", "Z-score threshold required to open a paired position", "Signals");
		_pExitThreshold = Param(nameof(ExitThreshold), 0.3m).SetRange(0m, 2m).SetDisplay("Exit Threshold", "Z-score threshold required to close the paired position", "Signals");
		_pCooldownBars = Param(nameof(CooldownBars), 6).SetRange(0, 120).SetDisplay("Cooldown Bars", "Closed candles to wait before another position change", "Risk");
		_pStopLoss = Param(nameof(StopLoss), 3m).SetRange(0.5m, 10m).SetDisplay("Stop Loss %", "Stop loss percentage", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromHours(4).TimeFrame()).SetDisplay("Candle Type", "Time frame for candles", "General");
		_pPairs = Param<string[]>(nameof(Pairs), []).SetDisplay("Pairs", "Disjoint primary|secondary ID pairs; empty uses Security and Security2Id", "Strategy");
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
		OwnTradeReceived += (_, t) =>
		{
			var security = t.Order.Security;
			var old = _filled.GetValueOrDefault(security);
			var signed = t.Order.Side == Sides.Buy ? t.Trade.Volume : -t.Trade.Volume;
			if (old == 0m || Math.Sign(old + signed) != Math.Sign(old))
				_entryPrices[security] = t.Trade.Price;
			else if (Math.Sign(old) == Math.Sign(signed))
				_entryPrices[security] = (_entryPrices[security] * Math.Abs(old) + t.Trade.Price * t.Trade.Volume) / (Math.Abs(old) + t.Trade.Volume);
			_filled[security] = old + signed;
		};
	}

	/// <summary>Security2Id.</summary>
	public string Security2Id { get => _pSecurity2Id.Value; set => _pSecurity2Id.Value = value; }
	/// <summary>Window Length.</summary>
	public int WindowLength { get => _pWindowLength.Value; set => _pWindowLength.Value = value; }
	/// <summary>Entry Threshold.</summary>
	public decimal EntryThreshold { get => _pEntryThreshold.Value; set => _pEntryThreshold.Value = value; }
	/// <summary>Exit Threshold.</summary>
	public decimal ExitThreshold { get => _pExitThreshold.Value; set => _pExitThreshold.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Stop Loss.</summary>
	public decimal StopLoss { get => _pStopLoss.Value; set => _pStopLoss.Value = value; }
	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Pairs.</summary>
	public string[] Pairs { get => _pPairs.Value; set => _pPairs.Value = value; }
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
		_pairs.Clear();
		_entryPrices.Clear();
		_filled.Clear();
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
		if (WindowLength < 2 || EntryThreshold <= ExitThreshold || ExitThreshold < 0m || CooldownBars < 0 || StopLoss < 0m)
			throw new InvalidOperationException("Complete ratio windows, ordered thresholds and nonnegative risk controls are required.");
		var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var ids in PairIds())
		{
			if (ids.Length != 2 || ids.Any(string.IsNullOrWhiteSpace) || ids.Any(id => !used.Add(id)))
				throw new InvalidOperationException("Pairs must contain two distinct, nonoverlapping instrument IDs.");
			_pairs.Add(new PairState(_basket.Single(s => string.Equals(s.Id, ids[0], StringComparison.OrdinalIgnoreCase)), _basket.Single(s => string.Equals(s.Id, ids[1], StringComparison.OrdinalIgnoreCase))));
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
		UpdatePairs();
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

	private IEnumerable<string[]> PairIds()
	{
		if (Pairs is { Length: > 0 })
		{
			foreach (var pair in Pairs)
				yield return pair?.Split('|').Select(id => id.Trim()).ToArray() ?? [];
			yield break;
		}

		yield return [Security?.Id, Security2Id];
	}

	private IEnumerable<string> InputIds() => PairIds().SelectMany(ids => ids);
	private void UpdatePairs()
	{
		foreach (var pair in _pairs)
		{
			pair.Ratios.Enqueue(_latest[pair.First].price / _latest[pair.Second].price);
			if (pair.Ratios.Count > WindowLength)
				pair.Ratios.Dequeue();
			if (pair.Ratios.Count < WindowLength)
				continue;
			var average = pair.Ratios.Average();
			var deviation = (decimal)Math.Sqrt((double)pair.Ratios.Average(value => (value - average) * (value - average)));
			var z = deviation == 0m ? 0m : (pair.Ratios.Last() - average) / deviation;
			var cooling = pair.Cooldown > 0;
			if (cooling)
				pair.Cooldown--;
			if (_pending.Any(order => order.State is not (OrderStates.Done or OrderStates.Failed)))
				continue;
			var first = GetPositionValue(pair.First, Portfolio).GetValueOrDefault();
			var second = GetPositionValue(pair.Second, Portfolio).GetValueOrDefault();
			if (first != 0m || second != 0m)
			{
				var legs = new[]
				{
					(security: pair.First, position: first),
					(security: pair.Second, position: second)
				};
				var profit = legs.Sum(leg => leg.position * (_latest[leg.security].price - _entryPrices.GetValueOrDefault(leg.security)));
				var gross = legs.Sum(leg => Math.Abs(leg.position) * _entryPrices.GetValueOrDefault(leg.security));
				var stopped = StopLoss > 0m && gross > 0m && profit <= -gross * StopLoss / 100m;
				if (stopped || first > 0m && z >= -ExitThreshold || first < 0m && z <= ExitThreshold)
				{
					_targets[pair.First] = _targets[pair.Second] = 0m;
					pair.Cooldown = CooldownBars;
				}
			}
			else if (!cooling && Math.Abs(z) >= EntryThreshold)
			{
				var firstUnits = Units(pair.First, Capital / (2m * _pairs.Count));
				var secondUnits = Units(pair.Second, Capital / (2m * _pairs.Count));
				if (firstUnits * _latest[pair.First].price < MinTradeUsd || secondUnits * _latest[pair.Second].price < MinTradeUsd || firstUnits < pair.First.MinVolume || secondUnits < pair.Second.MinVolume)
					continue;
				var side = z < 0m ? 1m : -1m;
				_targets[pair.First] = side * firstUnits;
				_targets[pair.Second] = -side * secondUnits;
				pair.Cooldown = CooldownBars;
			}
		}
	}
}
