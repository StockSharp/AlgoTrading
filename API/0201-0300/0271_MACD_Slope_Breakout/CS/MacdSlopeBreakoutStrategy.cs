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

/// <summary>Macd Slope Breakout strategy.</summary>
public class MacdSlopeBreakoutStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastEma;
	private readonly StrategyParam<int> _pSlowEma;
	private readonly StrategyParam<int> _pSignalMa;
	private readonly StrategyParam<int> _pSlopePeriod;
	private readonly StrategyParam<decimal> _pBreakoutMultiplier;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private ExponentialMovingAverage _signal;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private readonly Queue<decimal> _samples = [];
	private int _cooldown;
	private decimal? _previousValue;

	/// <summary>Initializes the strategy parameters.</summary>
	public MacdSlopeBreakoutStrategy()
	{
		_pFastEma = Param(nameof(FastEma), 12)
			.SetGreaterThanZero()
			.SetDisplay("Fast EMA", "Fast EMA period", "Indicator Parameters")
			.SetOptimize(8, 16, 2);
		_pSlowEma = Param(nameof(SlowEma), 26)
			.SetGreaterThanZero()
			.SetDisplay("Slow EMA", "Slow EMA period", "Indicator Parameters")
			.SetOptimize(20, 30, 2);
		_pSignalMa = Param(nameof(SignalMa), 9)
			.SetGreaterThanZero()
			.SetDisplay("Signal MA", "Signal MA period", "Indicator Parameters")
			.SetOptimize(7, 12, 1);
		_pSlopePeriod = Param(nameof(SlopePeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Slope Period", "Period for slope statistics calculation", "Strategy Parameters")
			.SetOptimize(10, 50, 5);
		_pBreakoutMultiplier = Param(nameof(BreakoutMultiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Breakout Multiplier", "Standard deviation multiplier for breakout detection", "Strategy Parameters")
			.SetOptimize(1.5m, 4m, 0.5m);
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk Management");
		_pCooldownBars = Param(nameof(CooldownBars), 1200)
			.SetRange(1, 5000)
			.SetDisplay("Cooldown Bars", "Bars to wait between orders", "Risk Management");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Fast Ema.</summary>
	public int FastEma
	{
		get => _pFastEma.Value;
		set => _pFastEma.Value = value;
	}

	/// <summary>Slow Ema.</summary>
	public int SlowEma
	{
		get => _pSlowEma.Value;
		set => _pSlowEma.Value = value;
	}

	/// <summary>Signal Ma.</summary>
	public int SignalMa
	{
		get => _pSignalMa.Value;
		set => _pSignalMa.Value = value;
	}

	/// <summary>Slope Period.</summary>
	public int SlopePeriod
	{
		get => _pSlopePeriod.Value;
		set => _pSlopePeriod.Value = value;
	}

	/// <summary>Breakout Multiplier.</summary>
	public decimal BreakoutMultiplier
	{
		get => _pBreakoutMultiplier.Value;
		set => _pBreakoutMultiplier.Value = value;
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
		_samples.Clear();
		_cooldown = default;
		_previousValue = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_fast = new ExponentialMovingAverage { Length = FastEma };
		_slow = new ExponentialMovingAverage { Length = SlowEma };
		_signal = new ExponentialMovingAverage { Length = SignalMa };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(0m, UnitTypes.Absolute), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
		foreach (var field in new[] { Level1Fields.BestBidPrice, Level1Fields.BestAskPrice })
		{
			var quote = new Subscription(DataType.Level1, Security);
			quote.MarketData.BuildField = field;
			SubscribeLevel1(quote).Start();
		}
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _fast);
			Plot(area, _slow);
			Plot(CreateChartArea(), _signal);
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
		var fast = CandleValue(_fast, candle);
		var slow = CandleValue(_slow, candle);
		if (!_fast.IsFormed || !_slow.IsFormed)
			return;
		var macd = fast - slow;
		var signal = NumberValue(_signal, macd, candle.OpenTime);
		if (!_signal.IsFormed)
			return;
		var indicatorValue = macd - signal;
		var previous = _previousValue;
		_previousValue = indicatorValue;
		if (previous is null)
			return;
		var value = indicatorValue - previous.Value;
		_samples.Enqueue(value);
		if (_samples.Count > SlopePeriod)
			_samples.Dequeue();
		if (_samples.Count < SlopePeriod)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var lower = mean - BreakoutMultiplier * sd;
		var upper = mean + BreakoutMultiplier * sd;
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? value <= mean || indicatorValue <= 0m : value >= mean || indicatorValue >= 0m)
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
			return;
		}
		if (cooling || sd <= 0m)
			return;
		var side = value > 0m && value > upper ? 1 : value < 0m && value < lower ? -1 : 0;
		if (side > 0 ? indicatorValue <= 0m : indicatorValue >= 0m)
			side = 0;
		if (side == 0)
			return;
		ApplyTarget(side * Volume);
		_cooldown = CooldownBars;
	}
}
