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

/// <summary>EMA 10 55 200 Long Only MTF trading rules.</summary>
public class Ema1055200LongOnlyMtfStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _emaLength1;
	private readonly StrategyParam<int> _emaLength2;
	private readonly StrategyParam<int> _emaLength3;
	private readonly StrategyParam<int> _emaLength4;
	private readonly StrategyParam<DataType> _dailyCandleType;
	private readonly StrategyParam<DataType> _weeklyCandleType;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previous12;
	private decimal? _previous23;
	private decimal? _previous14;
	private decimal? _previous13;

	/// <summary>Initializes the strategy parameters.</summary>
	public Ema1055200LongOnlyMtfStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromHours(4).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_emaLength1 = Param<int>(nameof(EmaLength1), 10).SetDisplay(nameof(EmaLength1), "EmaLength1 calculation length.", "Parameters");
		_emaLength2 = Param<int>(nameof(EmaLength2), 55).SetDisplay(nameof(EmaLength2), "EmaLength2 calculation length.", "Parameters");
		_emaLength3 = Param<int>(nameof(EmaLength3), 200).SetDisplay(nameof(EmaLength3), "EmaLength3 calculation length.", "Parameters");
		_emaLength4 = Param<int>(nameof(EmaLength4), 500).SetDisplay(nameof(EmaLength4), "EmaLength4 calculation length.", "Parameters");
		_dailyCandleType = Param<DataType>(nameof(DailyCandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(DailyCandleType), "Completed daily trend candles.", "Parameters");
		_weeklyCandleType = Param<DataType>(nameof(WeeklyCandleType), TimeSpan.FromDays(7).TimeFrame()).SetDisplay(nameof(WeeklyCandleType), "Completed weekly trend candles.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 5m).SetDisplay(nameof(StopLossPercent), "StopLossPercent threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>EmaLength1 calculation length.</summary>
	public int EmaLength1
	{
		get => _emaLength1.Value;
		set => _emaLength1.Value = value;
	}

	/// <summary>EmaLength2 calculation length.</summary>
	public int EmaLength2
	{
		get => _emaLength2.Value;
		set => _emaLength2.Value = value;
	}

	/// <summary>EmaLength3 calculation length.</summary>
	public int EmaLength3
	{
		get => _emaLength3.Value;
		set => _emaLength3.Value = value;
	}

	/// <summary>EmaLength4 calculation length.</summary>
	public int EmaLength4
	{
		get => _emaLength4.Value;
		set => _emaLength4.Value = value;
	}

	/// <summary>Completed daily trend candles.</summary>
	public DataType DailyCandleType
	{
		get => _dailyCandleType.Value;
		set => _dailyCandleType.Value = value;
	}

	/// <summary>Completed weekly trend candles.</summary>
	public DataType WeeklyCandleType
	{
		get => _weeklyCandleType.Value;
		set => _weeklyCandleType.Value = value;
	}

	/// <summary>StopLossPercent threshold.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previous12 = _previous23 = _previous14 = _previous13 = null;
		_priceArea = null;
		_indicators.Clear();
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
		_higherBuckets.Clear(); _higherValues.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || EmaLength1 < 1 || EmaLength2 < 1 || EmaLength3 < 1 || EmaLength4 < 1 || StopLossPercent <= 0m || !IsFrameValid(DailyCandleType) || !IsFrameValid(WeeklyCandleType))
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
		var a = Ema("a", EmaLength1, candle.ClosePrice, candle.OpenTime); var b = Ema("b", EmaLength2, candle.ClosePrice, candle.OpenTime); var c = Ema("c", EmaLength3, candle.ClosePrice, candle.OpenTime); var d = Ema("d", EmaLength4, candle.ClosePrice, candle.OpenTime);
		var dailyFast = Higher("dailyFast", (TimeSpan)DailyCandleType.Arg, EmaLength2, candle, true); var dailySlow = Higher("dailySlow", (TimeSpan)DailyCandleType.Arg, EmaLength3, candle, true);
		var weeklyFast = Higher("weeklyFast", (TimeSpan)WeeklyCandleType.Arg, EmaLength2, candle, true); var weeklySlow = Higher("weeklySlow", (TimeSpan)WeeklyCandleType.Arg, EmaLength3, candle, true);
		if (a is null || b is null || c is null || d is null) return;
		var cross12 = _previous12 <= 0m && a > b; var cross23 = _previous23 <= 0m && b > c; var cross14 = _previous14 <= 0m && a > d;
		var exit = _previous13 >= 0m && a < c || _previous14 >= 0m && a < d;
		_previous12 = a - b; _previous23 = b - c; _previous14 = a - d; _previous13 = a - c;
		if (!CanTrade()) return;
		if (Position > 0m && (exit || Risk(candle.ClosePrice, _entryPrice * StopLossPercent / 100m, 0m, 0m))) MoveTo(0m);
		else if (Position == 0m && dailyFast > dailySlow && weeklyFast > weeklySlow && (cross12 && candle.HighPrice > b || cross23 || cross14)) MoveTo(Volume);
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

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private IChartArea _priceArea;
	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (_indicators.TryGetValue(key, out var indicator))
			return indicator;

		indicator = create();
		_indicators.Add(key, indicator);
		if (_priceArea is { } area && key is "a" or "b" or "c" or "d")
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

	private decimal _entryPrice;
	private decimal _filledPosition;
	private decimal _bestPrice;

	private void TrackFill(Subscription subscription, MyTrade trade)
	{
		var current = Position;
		if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition)) _entryPrice = trade.Trade.Price;
		else if (Math.Abs(current) > Math.Abs(_filledPosition)) _entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
		if (current != 0m && (Math.Sign(current) != Math.Sign(_filledPosition) || Math.Abs(current) > Math.Abs(_filledPosition))) _bestPrice = _entryPrice;
		_filledPosition = current;
	}

	private bool Risk(decimal price, decimal stopDistance, decimal profitDistance, decimal trailingDistance)
	{
		if (Position == 0m) return false;
		var direction = Math.Sign(Position);
		_bestPrice = direction > 0 ? Math.Max(_bestPrice, price) : Math.Min(_bestPrice, price);
		return stopDistance > 0m && (price - _entryPrice) * direction <= -stopDistance
			|| profitDistance > 0m && (price - _entryPrice) * direction >= profitDistance
			|| trailingDistance > 0m && (_bestPrice - price) * direction >= trailingDistance;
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

}
