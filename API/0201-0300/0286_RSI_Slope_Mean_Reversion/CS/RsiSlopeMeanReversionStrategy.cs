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

/// <summary>Rsi Slope Mean Reversion strategy.</summary>
public class RsiSlopeMeanReversionStrategy : Strategy
{
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<int> _pSlopeLookback;
	private readonly StrategyParam<decimal> _pThresholdMultiplier;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pLongRsiLevel;
	private readonly StrategyParam<decimal> _pShortRsiLevel;
	private readonly StrategyParam<DataType> _pCandleType;
	private RelativeStrengthIndex _rsi;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private readonly Queue<decimal> _samples = [];
	private int _cooldown;
	private decimal? _previousValue;
	private bool _wasBelow;
	private bool _wasAbove;
	private bool _hasBand;

	/// <summary>Initializes the strategy parameters.</summary>
	public RsiSlopeMeanReversionStrategy()
	{
		_pRsiPeriod = Param(nameof(RsiPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("RSI Period", "Relative Strength Index period", "RSI Settings")
			.SetOptimize(5, 30, 5);
		_pSlopeLookback = Param(nameof(SlopeLookback), 20)
			.SetGreaterThanZero()
			.SetDisplay("Slope Lookback", "Period for slope statistics", "Slope Settings")
			.SetOptimize(10, 50, 5);
		_pThresholdMultiplier = Param(nameof(ThresholdMultiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Threshold Multiplier", "Standard deviation multiplier for entry threshold", "Slope Settings")
			.SetOptimize(1m, 3m, 0.5m);
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop loss as percentage of entry price", "Risk Management");
		_pCooldownBars = Param(nameof(CooldownBars), 1200)
			.SetRange(1, 5000)
			.SetDisplay("Cooldown Bars", "Bars to wait between orders", "Risk Management");
		_pLongRsiLevel = Param(nameof(LongRsiLevel), 40m)
			.SetRange(1m, 100m)
			.SetDisplay("Long RSI Level", "Maximum RSI level for long entries", "Signal Filters");
		_pShortRsiLevel = Param(nameof(ShortRsiLevel), 60m)
			.SetRange(1m, 100m)
			.SetDisplay("Short RSI Level", "Minimum RSI level for short entries", "Signal Filters");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
	}

	/// <summary>Slope Lookback.</summary>
	public int SlopeLookback
	{
		get => _pSlopeLookback.Value;
		set => _pSlopeLookback.Value = value;
	}

	/// <summary>Threshold Multiplier.</summary>
	public decimal ThresholdMultiplier
	{
		get => _pThresholdMultiplier.Value;
		set => _pThresholdMultiplier.Value = value;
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

	/// <summary>Long Rsi Level.</summary>
	public decimal LongRsiLevel
	{
		get => _pLongRsiLevel.Value;
		set => _pLongRsiLevel.Value = value;
	}

	/// <summary>Short Rsi Level.</summary>
	public decimal ShortRsiLevel
	{
		get => _pShortRsiLevel.Value;
		set => _pShortRsiLevel.Value = value;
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
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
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
		var indicatorValue = CandleValue(_rsi, candle);
		if (!_rsi.IsFormed)
			return;
		var previous = _previousValue;
		_previousValue = indicatorValue;
		if (previous is null)
			return;
		var value = indicatorValue - previous.Value;
		_samples.Enqueue(value);
		if (_samples.Count > SlopeLookback)
			_samples.Dequeue();
		if (_samples.Count < SlopeLookback)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var lower = mean - ThresholdMultiplier * sd;
		var upper = mean + ThresholdMultiplier * sd;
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
		if (side > 0 ? indicatorValue > LongRsiLevel : indicatorValue < ShortRsiLevel)
			side = 0;
		if (side == 0)
			return;
		ApplyTarget(side * Volume);
		_cooldown = CooldownBars;
	}
}
