namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Charting;
using StockSharp.Messages;

/// <summary>Supertrend RSI Divergence strategy.</summary>
public class SupertrendRsiDivergenceStrategy : Strategy
{
	private readonly StrategyParam<int> _pSupertrendPeriod;
	private readonly StrategyParam<decimal> _pSupertrendMultiplier;
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pDivergenceLookback;
	private SuperTrend _trend;
	private RelativeStrengthIndex _rsi;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public SupertrendRsiDivergenceStrategy()
	{
		_pSupertrendPeriod = Param(nameof(SupertrendPeriod), 10)
		.SetDisplay("Supertrend Period", "Supertrend ATR period", "Supertrend")

		.SetOptimize(5, 20, 1);
		_pSupertrendMultiplier = Param(nameof(SupertrendMultiplier), 3.0m)
		.SetDisplay("Supertrend Multiplier", "Supertrend ATR multiplier", "Supertrend")

		.SetOptimize(2.0m, 5.0m, 0.5m);
		_pRsiPeriod = Param(nameof(RsiPeriod), 14)
		.SetDisplay("RSI Period", "RSI period for divergence detection", "RSI")

		.SetOptimize(8, 20, 2);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pDivergenceLookback = Param(nameof(DivergenceLookback), 5).SetRange(2, 50);
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Supertrend Period.</summary>
	public int SupertrendPeriod
	{
		get => _pSupertrendPeriod.Value;
		set => _pSupertrendPeriod.Value = value;
	}

	/// <summary>Supertrend Multiplier.</summary>
	public decimal SupertrendMultiplier
	{
		get => _pSupertrendMultiplier.Value;
		set => _pSupertrendMultiplier.Value = value;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Divergence Lookback.</summary>
	public int DivergenceLookback
	{
		get => _pDivergenceLookback.Value;
		set => _pDivergenceLookback.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> Security is null ? [] : [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_pivots.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_trend = new SuperTrend { Length = SupertrendPeriod, Multiplier = SupertrendMultiplier };
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(2m, UnitTypes.Percent), new Unit(1m, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
		foreach (var field in new[] { Level1Fields.BestBidPrice, Level1Fields.BestAskPrice })
		{
			var quotes = new Subscription(DataType.Level1, Security);
			quotes.MarketData.BuildField = field;
			SubscribeLevel1(quotes).Start();
		}
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _trend);
			Plot(CreateChartArea(), _rsi);
		}
	}

	private void Plot(IChartArea area, IIndicator indicator)
	{
		var element = DrawIndicator(area, indicator);
		indicator.Changed += (_, value) =>
		{
			var data = area.Chart.CreateData();
			data.Group(value.Time).Add(element, value);
			area.Chart.Draw(data);
		};
	}

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading()
		&& (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

	private void ApplyTarget(decimal target)
	{
		var delta = target - Position;
		if (delta > 0m)
			_pendingOrder = BuyMarket(delta);
		else if (delta < 0m)
			_pendingOrder = SellMarket(-delta);
	}

	private static decimal CandleValue(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(candle);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var line = CandleValue(_trend, candle);
		var rsi = CandleValue(_rsi, candle);
		var divergence = Divergence();
		var ready = _pivots.Count >= DivergenceLookback * 2;
		if (_rsi.IsFormed)
		{
			_pivots.Add((candle.HighPrice, candle.LowPrice, rsi));
			if (_pivots.Count > DivergenceLookback * 2)
				_pivots.RemoveAt(0);
		}
		if (!ready || !_trend.IsFormed || !_rsi.IsFormed)
			return;
		var lower = 40m;
		var upper = 60m;
		TradeSignals(divergence > 0 && candle.ClosePrice > line && rsi < upper,
			divergence < 0 && candle.ClosePrice < line && rsi > lower,
			candle.ClosePrice < line || rsi >= upper, candle.ClosePrice > line || rsi <= lower);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (side != 0 && Math.Sign(Position) != side)
		{
			ApplyTarget(side * Volume);
			return;
		}
		if (Position > 0m ? closeLong : Position < 0m && closeShort)
			ApplyTarget(0m);
	}

	private readonly List<(decimal high, decimal low, decimal rsi)> _pivots = [];
	private int Divergence()
	{
		var n = DivergenceLookback;
		if (_pivots.Count < n * 2)
			return 0;
		var old = _pivots.Take(n).ToArray();
		var recent = _pivots.Skip(n).ToArray();
		var oldLow = old.OrderBy(x => x.low).First();
		var newLow = recent.OrderBy(x => x.low).First();
		var oldHigh = old.OrderByDescending(x => x.high).First();
		var newHigh = recent.OrderByDescending(x => x.high).First();
		if (newLow.low < oldLow.low && newLow.rsi > oldLow.rsi)
			return 1;
		return newHigh.high > oldHigh.high && newHigh.rsi < oldHigh.rsi ? -1 : 0;
	}

}
