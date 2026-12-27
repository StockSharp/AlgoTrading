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

/// <summary>CE XAU/USDT Strategy</summary>
public class CE_XAU_USDTStrategy : Strategy
{
	private readonly StrategyParam<int> _smaPeriod;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average;
	private decimal? _previousClose, _previousAverage;

	/// <summary>Initializes the strategy parameters.</summary>
	public CE_XAU_USDTStrategy()
	{
		_smaPeriod = Param<int>(nameof(SmaPeriod), 14).SetDisplay(nameof(SmaPeriod), "Close SMA length.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Close SMA length.</summary>
	public int SmaPeriod
	{
		get => _smaPeriod.Value;
		set => _smaPeriod.Value = value;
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
		_average = null; _previousClose = _previousAverage = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || SmaPeriod < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = SmaPeriod };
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
		var value = Read(_average, candle.ClosePrice, candle.OpenTime); var close = _previousClose; var prior = _previousAverage;
		_previousClose = candle.ClosePrice; _previousAverage = value;
		if (!CanTrade() || value is not decimal mean || close is not decimal previousClose || prior is not decimal previousMean) return;
		if (previousClose <= previousMean && candle.ClosePrice > mean) MoveTo(Volume);
		else if (previousClose >= previousMean && candle.ClosePrice < mean) MoveTo(-Volume);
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
