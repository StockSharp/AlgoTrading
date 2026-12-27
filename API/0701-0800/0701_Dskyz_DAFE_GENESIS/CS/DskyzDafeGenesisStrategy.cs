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

/// <summary>Dskyz DAFE GENESIS trading rules.</summary>
public class DskyzDafeGenesisStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _fastSmaLength;
	private readonly StrategyParam<int> _slowSmaLength;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<decimal> _longRsi;
	private readonly StrategyParam<decimal> _shortRsi;
	private readonly StrategyParam<int> _fastEmaLength;
	private readonly StrategyParam<int> _slowEmaLength;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public DskyzDafeGenesisStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_fastSmaLength = Param<int>(nameof(FastSmaLength), 9).SetDisplay(nameof(FastSmaLength), "FastSmaLength calculation length.", "Parameters");
		_slowSmaLength = Param<int>(nameof(SlowSmaLength), 30).SetDisplay(nameof(SlowSmaLength), "SlowSmaLength calculation length.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 9).SetDisplay(nameof(RsiLength), "RsiLength calculation length.", "Parameters");
		_longRsi = Param<decimal>(nameof(LongRsi), 55m).SetDisplay(nameof(LongRsi), "LongRsi threshold.", "Parameters");
		_shortRsi = Param<decimal>(nameof(ShortRsi), 45m).SetDisplay(nameof(ShortRsi), "ShortRsi threshold.", "Parameters");
		_fastEmaLength = Param<int>(nameof(FastEmaLength), 8).SetDisplay(nameof(FastEmaLength), "FastEmaLength calculation length.", "Parameters");
		_slowEmaLength = Param<int>(nameof(SlowEmaLength), 21).SetDisplay(nameof(SlowEmaLength), "SlowEmaLength calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>FastSmaLength calculation length.</summary>
	public int FastSmaLength
	{
		get => _fastSmaLength.Value;
		set => _fastSmaLength.Value = value;
	}

	/// <summary>SlowSmaLength calculation length.</summary>
	public int SlowSmaLength
	{
		get => _slowSmaLength.Value;
		set => _slowSmaLength.Value = value;
	}

	/// <summary>RsiLength calculation length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>LongRsi threshold.</summary>
	public decimal LongRsi
	{
		get => _longRsi.Value;
		set => _longRsi.Value = value;
	}

	/// <summary>ShortRsi threshold.</summary>
	public decimal ShortRsi
	{
		get => _shortRsi.Value;
		set => _shortRsi.Value = value;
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

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;

		_priceArea = null;
		_indicators.Clear();
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastSmaLength < 1 || SlowSmaLength < 1 || FastEmaLength < 1 || SlowEmaLength < 1 || RsiLength < 1 || LongRsi > 100m || ShortRsi < 0m || ShortRsi >= LongRsi)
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
		var fastMa = Mean("fastSma", FastSmaLength, candle.ClosePrice); var slowMa = Mean("slowSma", SlowSmaLength, candle.ClosePrice); var rsi = Rsi("rsi", RsiLength, candle.ClosePrice, candle.OpenTime);
		if (fast is null || slow is null || fastMa is null || slowMa is null || rsi is null || !CanTrade()) return;
		if (Position > 0m && fast < slow || Position < 0m && fast > slow) MoveTo(0m);
		else if (Position == 0m && fastMa > slowMa && rsi > LongRsi && fast > slow) MoveTo(Volume);
		else if (Position == 0m && fastMa < slowMa && rsi < ShortRsi && fast < slow) MoveTo(-Volume);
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

	private decimal? Rsi(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new RelativeStrengthIndex { Length = length }), value, time);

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
