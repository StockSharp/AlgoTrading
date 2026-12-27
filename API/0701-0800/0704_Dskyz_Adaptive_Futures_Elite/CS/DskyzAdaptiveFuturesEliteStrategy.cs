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

/// <summary>Dskyz Adaptive Futures Elite trading rules.</summary>
public class DskyzAdaptiveFuturesEliteStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _fastLength;
	private readonly StrategyParam<int> _slowLength;
	private readonly StrategyParam<int> _fastSmoothing;
	private readonly StrategyParam<int> _slowSmoothing;
	private readonly StrategyParam<bool> _isRsiFilterEnabled;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<decimal> _rsiThreshold;
	private readonly StrategyParam<bool> _isTrendFilterEnabled;
	private readonly StrategyParam<int> _trendLength;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousDifference;

	/// <summary>Initializes the strategy parameters.</summary>
	public DskyzAdaptiveFuturesEliteStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_fastLength = Param<int>(nameof(FastLength), 10).SetDisplay(nameof(FastLength), "FastLength calculation length.", "Parameters");
		_slowLength = Param<int>(nameof(SlowLength), 30).SetDisplay(nameof(SlowLength), "SlowLength calculation length.", "Parameters");
		_fastSmoothing = Param<int>(nameof(FastSmoothing), 2).SetDisplay(nameof(FastSmoothing), "FastSmoothing calculation length.", "Parameters");
		_slowSmoothing = Param<int>(nameof(SlowSmoothing), 30).SetDisplay(nameof(SlowSmoothing), "SlowSmoothing calculation length.", "Parameters");
		_isRsiFilterEnabled = Param<bool>(nameof(IsRsiFilterEnabled), true).SetDisplay(nameof(IsRsiFilterEnabled), "IsRsiFilterEnabled switch.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "RsiLength calculation length.", "Parameters");
		_rsiThreshold = Param<decimal>(nameof(RsiThreshold), 50m).SetDisplay(nameof(RsiThreshold), "RsiThreshold threshold.", "Parameters");
		_isTrendFilterEnabled = Param<bool>(nameof(IsTrendFilterEnabled), true).SetDisplay(nameof(IsTrendFilterEnabled), "IsTrendFilterEnabled switch.", "Parameters");
		_trendLength = Param<int>(nameof(TrendLength), 100).SetDisplay(nameof(TrendLength), "TrendLength calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>FastLength calculation length.</summary>
	public int FastLength
	{
		get => _fastLength.Value;
		set => _fastLength.Value = value;
	}

	/// <summary>SlowLength calculation length.</summary>
	public int SlowLength
	{
		get => _slowLength.Value;
		set => _slowLength.Value = value;
	}

	/// <summary>FastSmoothing calculation length.</summary>
	public int FastSmoothing
	{
		get => _fastSmoothing.Value;
		set => _fastSmoothing.Value = value;
	}

	/// <summary>SlowSmoothing calculation length.</summary>
	public int SlowSmoothing
	{
		get => _slowSmoothing.Value;
		set => _slowSmoothing.Value = value;
	}

	/// <summary>IsRsiFilterEnabled switch.</summary>
	public bool IsRsiFilterEnabled
	{
		get => _isRsiFilterEnabled.Value;
		set => _isRsiFilterEnabled.Value = value;
	}

	/// <summary>RsiLength calculation length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>RsiThreshold threshold.</summary>
	public decimal RsiThreshold
	{
		get => _rsiThreshold.Value;
		set => _rsiThreshold.Value = value;
	}

	/// <summary>IsTrendFilterEnabled switch.</summary>
	public bool IsTrendFilterEnabled
	{
		get => _isTrendFilterEnabled.Value;
		set => _isTrendFilterEnabled.Value = value;
	}

	/// <summary>TrendLength calculation length.</summary>
	public int TrendLength
	{
		get => _trendLength.Value;
		set => _trendLength.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousDifference = null;
		_priceArea = null;
		_indicators.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastLength < 1 || SlowLength < 1 || FastSmoothing < 1 || SlowSmoothing <= FastSmoothing || RsiLength < 1 || RsiThreshold < 0m || RsiThreshold >= 100m || TrendLength < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = _priceArea = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var fast = Adaptive("fast", FastLength, candle); var slow = Adaptive("slow", SlowLength, candle); var rsi = Rsi("rsi", RsiLength, candle.ClosePrice, candle.OpenTime); var trend = Ema("trend", TrendLength, candle.ClosePrice, candle.OpenTime);
		if (fast is null || slow is null) return;
		var difference = fast - slow; var previous = _previousDifference; _previousDifference = difference;
		if (!CanTrade() || previous is null || IsRsiFilterEnabled && rsi is null || IsTrendFilterEnabled && trend is null) return;
		if (previous <= 0m && difference > 0m && (!IsRsiFilterEnabled || rsi > RsiThreshold) && (!IsTrendFilterEnabled || candle.ClosePrice > trend) && Position <= 0m) MoveTo(Volume);
		else if (previous >= 0m && difference < 0m && (!IsRsiFilterEnabled || rsi < 100m - RsiThreshold) && (!IsTrendFilterEnabled || candle.ClosePrice < trend) && Position >= 0m) MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>() : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}
	private decimal? Adaptive(string key, int length, ICandleMessage candle) => Read(Indicator(key, () => new KaufmanAdaptiveMovingAverage { Length = length, FastSCPeriod = FastSmoothing, SlowSCPeriod = SlowSmoothing }), candle.ClosePrice, candle.OpenTime);
	private IChartArea _priceArea;
	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (_indicators.TryGetValue(key, out var indicator))
			return indicator;

		indicator = create();
		_indicators.Add(key, indicator);
		if (_priceArea is { } area && key is "trend")
		{
			var line = DrawIndicator(area, indicator);
			indicator.Changed += (_, value) =>
			{
				var data = area.Chart.CreateData();
				data.Group(value.Time).Add(line, value);
				area.Chart.Draw(data);
			};
		}
		return indicator;
	}

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private decimal? Rsi(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new RelativeStrengthIndex { Length = length }), value, time);

}
