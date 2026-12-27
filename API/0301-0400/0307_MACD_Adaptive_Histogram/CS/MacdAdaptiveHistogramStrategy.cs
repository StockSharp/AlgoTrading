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

/// <summary>MACD Adaptive Histogram strategy.</summary>
public class MacdAdaptiveHistogramStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastPeriod;
	private readonly StrategyParam<int> _pSlowPeriod;
	private readonly StrategyParam<int> _pSignalPeriod;
	private readonly StrategyParam<int> _pHistogramAvgPeriod;
	private readonly StrategyParam<decimal> _pStdDevMultiplier;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private MovingAverageConvergenceDivergenceSignal _macd;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private int _cooldown;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public MacdAdaptiveHistogramStrategy()
	{
		_pFastPeriod = Param(nameof(FastPeriod), 12)
			.SetRange(2, 50)
			.SetDisplay("Fast Period", "Fast EMA period for MACD", "MACD");
		_pSlowPeriod = Param(nameof(SlowPeriod), 26)
			.SetRange(3, 100)
			.SetDisplay("Slow Period", "Slow EMA period for MACD", "MACD");
		_pSignalPeriod = Param(nameof(SignalPeriod), 9)
			.SetRange(2, 50)
			.SetDisplay("Signal Period", "Signal line period for MACD", "MACD");
		_pHistogramAvgPeriod = Param(nameof(HistogramAvgPeriod), 20)
			.SetRange(5, 100)
			.SetDisplay("Histogram Avg Period", "Lookback period for histogram statistics", "Signals");
		_pStdDevMultiplier = Param(nameof(StdDevMultiplier), 2m)
			.SetRange(0.1m, 5m)
			.SetDisplay("StdDev Multiplier", "Standard deviation multiplier for adaptive thresholds", "Signals");
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetRange(0.5m, 10m)
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk");
		_pCooldownBars = Param(nameof(CooldownBars), 16)
			.SetRange(1, 200)
			.SetDisplay("Cooldown Bars", "Bars to wait after each order", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles for the strategy", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Fast Period.</summary>
	public int FastPeriod
	{
		get => _pFastPeriod.Value;
		set => _pFastPeriod.Value = value;
	}

	/// <summary>Slow Period.</summary>
	public int SlowPeriod
	{
		get => _pSlowPeriod.Value;
		set => _pSlowPeriod.Value = value;
	}

	/// <summary>Signal Period.</summary>
	public int SignalPeriod
	{
		get => _pSignalPeriod.Value;
		set => _pSignalPeriod.Value = value;
	}

	/// <summary>Histogram Avg Period.</summary>
	public int HistogramAvgPeriod
	{
		get => _pHistogramAvgPeriod.Value;
		set => _pHistogramAvgPeriod.Value = value;
	}

	/// <summary>Std Dev Multiplier.</summary>
	public decimal StdDevMultiplier
	{
		get => _pStdDevMultiplier.Value;
		set => _pStdDevMultiplier.Value = value;
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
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
		_cooldown = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_macd = new MovingAverageConvergenceDivergenceSignal();
		_macd.Macd.ShortMa.Length = FastPeriod;
		_macd.Macd.LongMa.Length = SlowPeriod;
		_macd.SignalMa.Length = SignalPeriod;
		_mean = new SimpleMovingAverage { Length = HistogramAvgPeriod };
		_deviation = new StandardDeviation { Length = HistogramAvgPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(0m, UnitTypes.Absolute), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
			Plot(CreateChartArea(), _macd);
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

	private static decimal NumberValue(IIndicator indicator, decimal number, DateTime time)
	{
		var value = indicator.Process(number, time, true);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var result = (MovingAverageConvergenceDivergenceSignalValue)_macd.Process(candle);
		if (!_macd.IsFormed || result.Macd is not decimal macd || result.Signal is not decimal signal)
			return;
		var histogram = macd - signal;
		var mean = NumberValue(_mean, histogram, candle.OpenTime);
		var deviation = NumberValue(_deviation, histogram, candle.OpenTime);
		if (!_mean.IsFormed || !_deviation.IsFormed)
			return;
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade || cooling)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? histogram <= mean : histogram >= mean)
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
			return;
		}
		var side = deviation > 0m && histogram > 0m && histogram >= mean + StdDevMultiplier * deviation ? 1
			: deviation > 0m && histogram < 0m && histogram <= mean - StdDevMultiplier * deviation ? -1 : 0;
		if (side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = CooldownBars;
		}
	}

}
