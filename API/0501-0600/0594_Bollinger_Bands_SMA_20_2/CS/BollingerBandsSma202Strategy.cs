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

/// <summary>Bollinger Bands SMA 20-2 Strategy</summary>
public class BollingerBandsSma202Strategy : Strategy
{
	private readonly StrategyParam<int> _bollingerLength;
	private readonly StrategyParam<decimal> _bollingerMultiplier;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average;
	private StandardDeviation _deviation;
	private decimal? _previousClose, _previousLower, _previousUpper;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerBandsSma202Strategy()
	{
		_bollingerLength = Param<int>(nameof(BollingerLength), 20).SetDisplay(nameof(BollingerLength), "Population close window.", "Parameters");
		_bollingerMultiplier = Param<decimal>(nameof(BollingerMultiplier), 2m).SetDisplay(nameof(BollingerMultiplier), "Population standard-deviation multiplier.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Population close window.</summary>
	public int BollingerLength
	{
		get => _bollingerLength.Value;
		set => _bollingerLength.Value = value;
	}

	/// <summary>Population standard-deviation multiplier.</summary>
	public decimal BollingerMultiplier
	{
		get => _bollingerMultiplier.Value;
		set => _bollingerMultiplier.Value = value;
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
		_average = null; _deviation = null;
		_previousClose = _previousLower = _previousUpper = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BollingerLength < 2 || BollingerMultiplier <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = BollingerLength }; _deviation = new() { Length = BollingerLength };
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
		var mean = Read(_average, candle.ClosePrice, candle.OpenTime); var sd = Read(_deviation, candle.ClosePrice, candle.OpenTime);
		if (mean is not decimal center || sd is not decimal spread) return;
		var lower = center - BollingerMultiplier * spread; var upper = center + BollingerMultiplier * spread;
		var previousClose = _previousClose; var previousLower = _previousLower; var previousUpper = _previousUpper;
		_previousClose = candle.ClosePrice; _previousLower = lower; _previousUpper = upper;
		if (!CanTrade() || previousClose is not decimal close || previousLower is not decimal low || previousUpper is not decimal high) return;
		if (close <= low && candle.ClosePrice > lower) MoveTo(Volume);
		else if (close >= high && candle.ClosePrice < upper) MoveTo(-Volume);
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
