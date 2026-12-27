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

/// <summary>Ema Crossover Filters trading rules.</summary>
public class EmaCrossoverFiltersStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _fastEmaLength;
	private readonly StrategyParam<int> _filterEmaLength;
	private readonly StrategyParam<int> _mediumEmaLength;
	private readonly StrategyParam<int> _slowEmaLength;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousEntry;
	private decimal? _previousExit;

	/// <summary>Initializes the strategy parameters.</summary>
	public EmaCrossoverFiltersStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_fastEmaLength = Param<int>(nameof(FastEmaLength), 9).SetDisplay(nameof(FastEmaLength), "FastEmaLength calculation length.", "Parameters");
		_filterEmaLength = Param<int>(nameof(FilterEmaLength), 50).SetDisplay(nameof(FilterEmaLength), "FilterEmaLength calculation length.", "Parameters");
		_mediumEmaLength = Param<int>(nameof(MediumEmaLength), 100).SetDisplay(nameof(MediumEmaLength), "MediumEmaLength calculation length.", "Parameters");
		_slowEmaLength = Param<int>(nameof(SlowEmaLength), 200).SetDisplay(nameof(SlowEmaLength), "SlowEmaLength calculation length.", "Parameters");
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

	/// <summary>FilterEmaLength calculation length.</summary>
	public int FilterEmaLength
	{
		get => _filterEmaLength.Value;
		set => _filterEmaLength.Value = value;
	}

	/// <summary>MediumEmaLength calculation length.</summary>
	public int MediumEmaLength
	{
		get => _mediumEmaLength.Value;
		set => _mediumEmaLength.Value = value;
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
		_previousEntry = _previousExit = null;
		_priceArea = null;
		_indicators.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaLength < 1 || FilterEmaLength < 1 || MediumEmaLength < 1 || SlowEmaLength < 1)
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
		var fast = Ema("fast", FastEmaLength, candle.ClosePrice, candle.OpenTime); var filter = Ema("filter", FilterEmaLength, candle.ClosePrice, candle.OpenTime);
		var medium = Ema("medium", MediumEmaLength, candle.ClosePrice, candle.OpenTime); var slow = Ema("slow", SlowEmaLength, candle.ClosePrice, candle.OpenTime);
		if (fast is null || filter is null || medium is null || slow is null) return;
		var entry = medium - slow; var exit = medium - filter; var beforeEntry = _previousEntry; var beforeExit = _previousExit; _previousEntry = entry; _previousExit = exit;
		if (!CanTrade() || beforeEntry is null) return;
		if (Position > 0m && beforeExit >= 0m && exit < 0m || Position < 0m && beforeExit <= 0m && exit > 0m) MoveTo(0m);
		else if (beforeEntry <= 0m && entry > 0m && fast > filter && Position <= 0m) MoveTo(Volume);
		else if (beforeEntry >= 0m && entry < 0m && fast < filter && Position >= 0m) MoveTo(-Volume);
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
		if (_priceArea is { } area && key is "fast" or "filter" or "medium" or "slow")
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

}
