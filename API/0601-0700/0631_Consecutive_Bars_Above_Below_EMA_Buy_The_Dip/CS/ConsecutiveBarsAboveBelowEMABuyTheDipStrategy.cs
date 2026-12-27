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

/// <summary>Consecutive Bars Above Below EMA Buy The Dip</summary>
public class ConsecutiveBarsAboveBelowEmaBuyTheDipStrategy : Strategy
{
	private readonly StrategyParam<int> _averageLength;
	private readonly StrategyParam<int> _consecutiveBars;
	private readonly StrategyParam<bool> _isEma;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private IIndicator _average;
	private decimal? _previousHigh;
	private int _below;

	/// <summary>Initializes the strategy parameters.</summary>
	public ConsecutiveBarsAboveBelowEmaBuyTheDipStrategy()
	{
		_averageLength = Param<int>(nameof(AverageLength), 20).SetDisplay(nameof(AverageLength), "Close moving-average length.", "Parameters");
		_consecutiveBars = Param<int>(nameof(ConsecutiveBars), 3).SetDisplay(nameof(ConsecutiveBars), "Required consecutive closes strictly below the average.", "Parameters");
		_isEma = Param<bool>(nameof(IsEma), true).SetDisplay(nameof(IsEma), "Use EMA rather than SMA.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Close moving-average length.</summary>
	public int AverageLength
	{
		get => _averageLength.Value;
		set => _averageLength.Value = value;
	}

	/// <summary>Required consecutive closes strictly below the average.</summary>
	public int ConsecutiveBars
	{
		get => _consecutiveBars.Value;
		set => _consecutiveBars.Value = value;
	}

	/// <summary>Use EMA rather than SMA.</summary>
	public bool IsEma
	{
		get => _isEma.Value;
		set => _isEma.Value = value;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_average = null; _previousHigh = null; _below = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || AverageLength < 1 || ConsecutiveBars < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = IsEma ? new ExponentialMovingAverage { Length = AverageLength } : new SimpleMovingAverage { Length = AverageLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _average);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var mean = Read(_average, candle.ClosePrice, candle.OpenTime); var previousHigh = _previousHigh; _previousHigh = candle.HighPrice;
		if (mean is not decimal average) return; _below = candle.ClosePrice < average ? Math.Min(ConsecutiveBars, _below + 1) : 0;
		if (!CanTrade()) return;
		if (Position > 0m && previousHigh is decimal high && candle.ClosePrice > high) MoveTo(0m);
		else if (Position == 0m && _below >= ConsecutiveBars) MoveTo(Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed ? result.GetValue<decimal>() : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

}
