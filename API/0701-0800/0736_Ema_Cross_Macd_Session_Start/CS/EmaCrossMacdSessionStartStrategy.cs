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

/// <summary>Ema Cross Macd Session Start trading rules.</summary>
public class EmaCrossMacdSessionStartStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _fastEmaLength;
	private readonly StrategyParam<int> _slowEmaLength;
	private readonly StrategyParam<int> _macdFastPeriod;
	private readonly StrategyParam<int> _macdSlowPeriod;
	private readonly StrategyParam<int> _macdSignalPeriod;
	private readonly StrategyParam<int> _sessionStartHour;
	private readonly StrategyParam<int> _sessionEndHour;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousDifference;
	private bool _wasInSession;

	/// <summary>Initializes the strategy parameters.</summary>
	public EmaCrossMacdSessionStartStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_fastEmaLength = Param<int>(nameof(FastEmaLength), 9).SetDisplay(nameof(FastEmaLength), "FastEmaLength calculation length.", "Parameters");
		_slowEmaLength = Param<int>(nameof(SlowEmaLength), 21).SetDisplay(nameof(SlowEmaLength), "SlowEmaLength calculation length.", "Parameters");
		_macdFastPeriod = Param<int>(nameof(MacdFastPeriod), 12).SetDisplay(nameof(MacdFastPeriod), "MacdFastPeriod calculation length.", "Parameters");
		_macdSlowPeriod = Param<int>(nameof(MacdSlowPeriod), 26).SetDisplay(nameof(MacdSlowPeriod), "MacdSlowPeriod calculation length.", "Parameters");
		_macdSignalPeriod = Param<int>(nameof(MacdSignalPeriod), 9).SetDisplay(nameof(MacdSignalPeriod), "MacdSignalPeriod calculation length.", "Parameters");
		_sessionStartHour = Param<int>(nameof(SessionStartHour), 9).SetDisplay(nameof(SessionStartHour), "SessionStartHour calculation length.", "Parameters");
		_sessionEndHour = Param<int>(nameof(SessionEndHour), 18).SetDisplay(nameof(SessionEndHour), "SessionEndHour calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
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

	/// <summary>MacdFastPeriod calculation length.</summary>
	public int MacdFastPeriod
	{
		get => _macdFastPeriod.Value;
		set => _macdFastPeriod.Value = value;
	}

	/// <summary>MacdSlowPeriod calculation length.</summary>
	public int MacdSlowPeriod
	{
		get => _macdSlowPeriod.Value;
		set => _macdSlowPeriod.Value = value;
	}

	/// <summary>MacdSignalPeriod calculation length.</summary>
	public int MacdSignalPeriod
	{
		get => _macdSignalPeriod.Value;
		set => _macdSignalPeriod.Value = value;
	}

	/// <summary>SessionStartHour calculation length.</summary>
	public int SessionStartHour
	{
		get => _sessionStartHour.Value;
		set => _sessionStartHour.Value = value;
	}

	/// <summary>SessionEndHour calculation length.</summary>
	public int SessionEndHour
	{
		get => _sessionEndHour.Value;
		set => _sessionEndHour.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousDifference = null; _wasInSession = false;
		_priceArea = null;
		_indicators.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaLength < 1 || SlowEmaLength < 1 || MacdFastPeriod < 1 || MacdSlowPeriod <= MacdFastPeriod || MacdSignalPeriod < 1 || SessionStartHour < 0 || SessionStartHour > 23 || SessionEndHour < 0 || SessionEndHour > 24 || SessionStartHour == SessionEndHour)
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
		var fast = Ema("fast", FastEmaLength, candle.ClosePrice, candle.OpenTime); var slow = Ema("slow", SlowEmaLength, candle.ClosePrice, candle.OpenTime);
		var macdFast = Ema("macdFast", MacdFastPeriod, candle.ClosePrice, candle.OpenTime); var macdSlow = Ema("macdSlow", MacdSlowPeriod, candle.ClosePrice, candle.OpenTime);
		var signal = macdFast is not null && macdSlow is not null ? Ema("signal", MacdSignalPeriod, macdFast.Value - macdSlow.Value, candle.OpenTime) : null;
		var active = InSession(candle.OpenTime, SessionStartHour, SessionEndHour); var first = active && !_wasInSession; _wasInSession = active;
		if (fast is null || slow is null || signal is null) return;
		var difference = fast - slow; var before = _previousDifference; _previousDifference = difference;
		if (!CanTrade()) return;
		var up = before <= 0m && difference > 0m; var down = before >= 0m && difference < 0m;
		if (Position != 0m && (!active || Position > 0m && down || Position < 0m && up)) MoveTo(0m);
		else if (active && Position <= 0m && (up || first && difference > 0m) && macdFast - macdSlow > signal) MoveTo(Volume);
		else if (active && Position >= 0m && (down || first && difference < 0m) && macdFast - macdSlow < signal) MoveTo(-Volume);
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

	private static bool InSession(DateTime time, int start, int end) => start < end ? time.Hour >= start && time.Hour < end : time.Hour >= start || time.Hour < end;
}
