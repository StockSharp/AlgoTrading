namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Macd Slope Mean Reversion strategy.</summary>
public class MacdSlopeMeanReversionStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastMacdPeriod;
	private readonly StrategyParam<int> _pSlowMacdPeriod;
	private readonly StrategyParam<int> _pSignalMacdPeriod;
	private readonly StrategyParam<int> _pLookbackPeriod;
	private readonly StrategyParam<decimal> _pDeviationMultiplier;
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
	private bool _wasBelow;
	private bool _wasAbove;
	private bool _hasBand;

	/// <summary>Initializes the strategy parameters.</summary>
	public MacdSlopeMeanReversionStrategy()
	{
		_pFastMacdPeriod = Param(nameof(FastMacdPeriod), 12)
			.SetGreaterThanZero()
			.SetDisplay("MACD Fast", "Fast EMA period for MACD", "Indicator Parameters")
			.SetOptimize(8, 20, 2);
		_pSlowMacdPeriod = Param(nameof(SlowMacdPeriod), 26)
			.SetGreaterThanZero()
			.SetDisplay("MACD Slow", "Slow EMA period for MACD", "Indicator Parameters")
			.SetOptimize(20, 40, 2);
		_pSignalMacdPeriod = Param(nameof(SignalMacdPeriod), 9)
			.SetGreaterThanZero()
			.SetDisplay("MACD Signal", "Signal line period for MACD", "Indicator Parameters")
			.SetOptimize(5, 15, 2);
		_pLookbackPeriod = Param(nameof(LookbackPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Lookback Period", "Period for slope statistics", "Strategy Parameters")
			.SetOptimize(10, 50, 5);
		_pDeviationMultiplier = Param(nameof(DeviationMultiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Deviation Multiplier", "Multiplier for standard deviation to determine entry threshold", "Strategy Parameters")
			.SetOptimize(1m, 3m, 0.5m);
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop loss percentage from entry price", "Risk Management");
		_pCooldownBars = Param(nameof(CooldownBars), 1200)
			.SetRange(1, 5000)
			.SetDisplay("Cooldown Bars", "Bars to wait between orders", "Risk Management");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Fast Macd Period.</summary>
	public int FastMacdPeriod
	{
		get => _pFastMacdPeriod.Value;
		set => _pFastMacdPeriod.Value = value;
	}

	/// <summary>Slow Macd Period.</summary>
	public int SlowMacdPeriod
	{
		get => _pSlowMacdPeriod.Value;
		set => _pSlowMacdPeriod.Value = value;
	}

	/// <summary>Signal Macd Period.</summary>
	public int SignalMacdPeriod
	{
		get => _pSignalMacdPeriod.Value;
		set => _pSignalMacdPeriod.Value = value;
	}

	/// <summary>Lookback Period.</summary>
	public int LookbackPeriod
	{
		get => _pLookbackPeriod.Value;
		set => _pLookbackPeriod.Value = value;
	}

	/// <summary>Deviation Multiplier.</summary>
	public decimal DeviationMultiplier
	{
		get => _pDeviationMultiplier.Value;
		set => _pDeviationMultiplier.Value = value;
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
		_wasBelow = default;
		_wasAbove = default;
		_hasBand = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_fast = new ExponentialMovingAverage { Length = FastMacdPeriod };
		_slow = new ExponentialMovingAverage { Length = SlowMacdPeriod };
		_signal = new ExponentialMovingAverage { Length = SignalMacdPeriod };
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
		}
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
		if (_samples.Count > LookbackPeriod)
			_samples.Dequeue();
		if (_samples.Count < LookbackPeriod)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var lower = mean - DeviationMultiplier * sd;
		var upper = mean + DeviationMultiplier * sd;
		var returnedFromLow = _hasBand && _wasBelow && value >= lower;
		var returnedFromHigh = _hasBand && _wasAbove && value <= upper;
		_wasBelow = value < lower;
		_wasAbove = value > upper;
		_hasBand = true;
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? value >= mean : value <= mean)
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
			return;
		}
		if (cooling || sd <= 0m)
			return;
		var side = returnedFromLow ? 1 : returnedFromHigh ? -1 : 0;
		if (side > 0 ? indicatorValue >= 0m : indicatorValue <= 0m)
			side = 0;
		if (side == 0)
			return;
		ApplyTarget(side * Volume);
		_cooldown = CooldownBars;
	}
}
