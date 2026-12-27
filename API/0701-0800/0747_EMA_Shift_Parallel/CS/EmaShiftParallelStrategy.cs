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

/// <summary>EMA Shift Parallel trading rules.</summary>
public class EmaShiftParallelStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<bool> _isLongEnabled;
	private readonly StrategyParam<bool> _isShortEnabled;
	private readonly StrategyParam<int> _fastEmaLength;
	private readonly StrategyParam<int> _slowEmaLength;
	private readonly StrategyParam<decimal> _longShiftPercent;
	private readonly StrategyParam<decimal> _shortShiftPercent;
	private readonly StrategyParam<decimal> _longStopPercent;
	private readonly StrategyParam<decimal> _shortStopPercent;
	private readonly StrategyParam<decimal> _longTrailingActivationPercent;
	private readonly StrategyParam<decimal> _shortTrailingActivationPercent;
	private readonly StrategyParam<decimal> _longTrailingOffsetPercent;
	private readonly StrategyParam<decimal> _shortTrailingOffsetPercent;
	private readonly StrategyParam<bool> _isCloseSignalEnabled;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousLong;
	private decimal? _previousShort;

	/// <summary>Initializes the strategy parameters.</summary>
	public EmaShiftParallelStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_isLongEnabled = Param<bool>(nameof(IsLongEnabled), true).SetDisplay(nameof(IsLongEnabled), "IsLongEnabled switch.", "Parameters");
		_isShortEnabled = Param<bool>(nameof(IsShortEnabled), true).SetDisplay(nameof(IsShortEnabled), "IsShortEnabled switch.", "Parameters");
		_fastEmaLength = Param<int>(nameof(FastEmaLength), 10).SetDisplay(nameof(FastEmaLength), "FastEmaLength calculation length.", "Parameters");
		_slowEmaLength = Param<int>(nameof(SlowEmaLength), 30).SetDisplay(nameof(SlowEmaLength), "SlowEmaLength calculation length.", "Parameters");
		_longShiftPercent = Param<decimal>(nameof(LongShiftPercent), 0.1m).SetDisplay(nameof(LongShiftPercent), "LongShiftPercent threshold.", "Parameters");
		_shortShiftPercent = Param<decimal>(nameof(ShortShiftPercent), 0.1m).SetDisplay(nameof(ShortShiftPercent), "ShortShiftPercent threshold.", "Parameters");
		_longStopPercent = Param<decimal>(nameof(LongStopPercent), 2m).SetDisplay(nameof(LongStopPercent), "LongStopPercent threshold.", "Parameters");
		_shortStopPercent = Param<decimal>(nameof(ShortStopPercent), 2m).SetDisplay(nameof(ShortStopPercent), "ShortStopPercent threshold.", "Parameters");
		_longTrailingActivationPercent = Param<decimal>(nameof(LongTrailingActivationPercent), 1m).SetDisplay(nameof(LongTrailingActivationPercent), "LongTrailingActivationPercent threshold.", "Parameters");
		_shortTrailingActivationPercent = Param<decimal>(nameof(ShortTrailingActivationPercent), 1m).SetDisplay(nameof(ShortTrailingActivationPercent), "ShortTrailingActivationPercent threshold.", "Parameters");
		_longTrailingOffsetPercent = Param<decimal>(nameof(LongTrailingOffsetPercent), 0.5m).SetDisplay(nameof(LongTrailingOffsetPercent), "LongTrailingOffsetPercent threshold.", "Parameters");
		_shortTrailingOffsetPercent = Param<decimal>(nameof(ShortTrailingOffsetPercent), 0.5m).SetDisplay(nameof(ShortTrailingOffsetPercent), "ShortTrailingOffsetPercent threshold.", "Parameters");
		_isCloseSignalEnabled = Param<bool>(nameof(IsCloseSignalEnabled), true).SetDisplay(nameof(IsCloseSignalEnabled), "IsCloseSignalEnabled switch.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>IsLongEnabled switch.</summary>
	public bool IsLongEnabled
	{
		get => _isLongEnabled.Value;
		set => _isLongEnabled.Value = value;
	}

	/// <summary>IsShortEnabled switch.</summary>
	public bool IsShortEnabled
	{
		get => _isShortEnabled.Value;
		set => _isShortEnabled.Value = value;
	}

	/// <summary>FastEmaLength calculation length.</summary>
	public int FastEmaLength
	{
		get => _fastEmaLength.Value;
		set => _fastEmaLength.Value = value;
	}

	/// <summary>SlowEmaLength calculation length.</summary>
	public int SlowEmaLength
	{
		get => _slowEmaLength.Value;
		set => _slowEmaLength.Value = value;
	}

	/// <summary>LongShiftPercent threshold.</summary>
	public decimal LongShiftPercent
	{
		get => _longShiftPercent.Value;
		set => _longShiftPercent.Value = value;
	}

	/// <summary>ShortShiftPercent threshold.</summary>
	public decimal ShortShiftPercent
	{
		get => _shortShiftPercent.Value;
		set => _shortShiftPercent.Value = value;
	}

	/// <summary>LongStopPercent threshold.</summary>
	public decimal LongStopPercent
	{
		get => _longStopPercent.Value;
		set => _longStopPercent.Value = value;
	}

	/// <summary>ShortStopPercent threshold.</summary>
	public decimal ShortStopPercent
	{
		get => _shortStopPercent.Value;
		set => _shortStopPercent.Value = value;
	}

	/// <summary>LongTrailingActivationPercent threshold.</summary>
	public decimal LongTrailingActivationPercent
	{
		get => _longTrailingActivationPercent.Value;
		set => _longTrailingActivationPercent.Value = value;
	}

	/// <summary>ShortTrailingActivationPercent threshold.</summary>
	public decimal ShortTrailingActivationPercent
	{
		get => _shortTrailingActivationPercent.Value;
		set => _shortTrailingActivationPercent.Value = value;
	}

	/// <summary>LongTrailingOffsetPercent threshold.</summary>
	public decimal LongTrailingOffsetPercent
	{
		get => _longTrailingOffsetPercent.Value;
		set => _longTrailingOffsetPercent.Value = value;
	}

	/// <summary>ShortTrailingOffsetPercent threshold.</summary>
	public decimal ShortTrailingOffsetPercent
	{
		get => _shortTrailingOffsetPercent.Value;
		set => _shortTrailingOffsetPercent.Value = value;
	}

	/// <summary>IsCloseSignalEnabled switch.</summary>
	public bool IsCloseSignalEnabled
	{
		get => _isCloseSignalEnabled.Value;
		set => _isCloseSignalEnabled.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousLong = _previousShort = null;
		_priceArea = null;
		_indicators.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaLength < 1 || SlowEmaLength < 1 || LongShiftPercent < 0m || LongShiftPercent >= 100m || ShortShiftPercent < 0m || LongStopPercent <= 0m || ShortStopPercent <= 0m || LongTrailingActivationPercent < 0m || ShortTrailingActivationPercent < 0m || LongTrailingOffsetPercent <= 0m || ShortTrailingOffsetPercent <= 0m)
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
		var fast = Ema("fast", FastEmaLength, candle.ClosePrice, candle.OpenTime); var slow = Ema("slow", SlowEmaLength, candle.ClosePrice, candle.OpenTime); if (fast is null || slow is null) return;
		var longDiff = fast * (1m - LongShiftPercent / 100m) - slow; var shortDiff = fast * (1m + ShortShiftPercent / 100m) - slow;
		var beforeLong = _previousLong; var beforeShort = _previousShort; _previousLong = longDiff; _previousShort = shortDiff;
		if (!CanTrade()) return;
		Risk(candle.ClosePrice, 0m, 0m, 0m);
		var activation = Position > 0m ? LongTrailingActivationPercent : ShortTrailingActivationPercent; var offset = Position > 0m ? LongTrailingOffsetPercent : ShortTrailingOffsetPercent;
		var trail = Position != 0m && (_bestPrice - _entryPrice) * Math.Sign(Position) >= _entryPrice * activation / 100m ? _entryPrice * offset / 100m : 0m;
		if (Position != 0m && (Risk(candle.ClosePrice, _entryPrice * (Position > 0m ? LongStopPercent : ShortStopPercent) / 100m, 0m, trail)
			|| IsCloseSignalEnabled && (Position > 0m && beforeLong >= 0m && longDiff < 0m || Position < 0m && beforeShort <= 0m && shortDiff > 0m))) MoveTo(0m);
		else if (IsLongEnabled && beforeLong <= 0m && longDiff > 0m && Position <= 0m) MoveTo(Volume);
		else if (IsShortEnabled && beforeShort >= 0m && shortDiff < 0m && Position >= 0m) MoveTo(-Volume);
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
		if (_priceArea is { } area && key is "fast" or "slow")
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

}
