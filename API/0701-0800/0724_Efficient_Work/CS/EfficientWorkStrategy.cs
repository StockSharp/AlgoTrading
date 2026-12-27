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

/// <summary>Efficient Work trading rules.</summary>
public class EfficientWorkStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _maPeriod;
	private readonly StrategyParam<int> _mediumTfMultiplier;
	private readonly StrategyParam<int> _highTfMultiplier;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public EfficientWorkStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_maPeriod = Param<int>(nameof(MaPeriod), 20).SetDisplay(nameof(MaPeriod), "MaPeriod calculation length.", "Parameters");
		_mediumTfMultiplier = Param<int>(nameof(MediumTfMultiplier), 5).SetDisplay(nameof(MediumTfMultiplier), "MediumTfMultiplier calculation length.", "Parameters");
		_highTfMultiplier = Param<int>(nameof(HighTfMultiplier), 10).SetDisplay(nameof(HighTfMultiplier), "HighTfMultiplier calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>MaPeriod calculation length.</summary>
	public int MaPeriod
	{
		get => _maPeriod.Value;
		set => _maPeriod.Value = value;
	}

	/// <summary>MediumTfMultiplier calculation length.</summary>
	public int MediumTfMultiplier
	{
		get => _mediumTfMultiplier.Value;
		set => _mediumTfMultiplier.Value = value;
	}

	/// <summary>HighTfMultiplier calculation length.</summary>
	public int HighTfMultiplier
	{
		get => _highTfMultiplier.Value;
		set => _highTfMultiplier.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;

		_indicators.Clear();
		_windows.Clear();
		_higherBuckets.Clear(); _higherValues.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || MaPeriod < 1 || MediumTfMultiplier < 2 || HighTfMultiplier <= MediumTfMultiplier)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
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
		var basis = (TimeSpan)CandleType.Arg; var fast = Mean("base", MaPeriod, candle.ClosePrice);
		var medium = Higher("medium", TimeSpan.FromTicks(basis.Ticks * MediumTfMultiplier), MaPeriod, candle, false); var high = Higher("high", TimeSpan.FromTicks(basis.Ticks * HighTfMultiplier), MaPeriod, candle, false);
		if (!CanTrade() || fast is null || medium is null || high is null) return;
		if (fast > medium && fast > high && Position <= 0m) MoveTo(Volume);
		else if (fast < medium && fast < high && Position >= 0m) MoveTo(-Volume);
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

	private decimal? Mean(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Average();
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

	private readonly Dictionary<string, (DateTime bucket, int count)> _higherBuckets = new();
	private readonly Dictionary<string, decimal?> _higherValues = new();

	private decimal? Higher(string key, TimeSpan frame, int length, ICandleMessage candle, bool isEma)
	{
		var basis = (TimeSpan)CandleType.Arg; var bucket = new DateTime(candle.OpenTime.Ticks / frame.Ticks * frame.Ticks, DateTimeKind.Utc);
		var count = _higherBuckets.TryGetValue(key, out var old) && old.bucket == bucket ? old.count + 1 : candle.OpenTime == bucket ? 1 : 0;
		_higherBuckets[key] = (bucket, count);
		if (candle.OpenTime + basis == bucket + frame && count == frame.Ticks / basis.Ticks)
			_higherValues[key] = isEma ? Ema("higher:" + key, length, candle.ClosePrice, candle.OpenTime) : Mean("higher:" + key, length, candle.ClosePrice);
		return _higherValues.TryGetValue(key, out var value) ? value : null;
	}

	private bool IsFrameValid(DataType type) => type?.Arg is TimeSpan frame && CandleType.Arg is TimeSpan basis && frame >= basis && frame.Ticks % basis.Ticks == 0;

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (!_indicators.TryGetValue(key, out var indicator)) _indicators.Add(key, indicator = create());
		return indicator;
	}

}
