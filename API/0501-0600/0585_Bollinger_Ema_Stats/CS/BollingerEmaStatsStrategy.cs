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

/// <summary>Mean reversion using distinct population entry and frozen stop bands with a moving EMA exit.</summary>
public class BollingerEmaStatsStrategy : Strategy
{
	private readonly StrategyParam<int> _bollingerLength;
	private readonly StrategyParam<decimal> _entryMultiplier;
	private readonly StrategyParam<decimal> _stopMultiplier;
	private readonly StrategyParam<int> _emaPeriod;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average;
	private StandardDeviation _deviation;
	private ExponentialMovingAverage _ema;
	private decimal _stopPrice;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerEmaStatsStrategy()
	{
		_bollingerLength = Param<int>(nameof(BollingerLength), 20).SetDisplay(nameof(BollingerLength), "Population close band length.", "Parameters");
		_entryMultiplier = Param<decimal>(nameof(EntryMultiplier), 2m).SetDisplay(nameof(EntryMultiplier), "Positive entry-band deviation multiplier.", "Parameters");
		_stopMultiplier = Param<decimal>(nameof(StopMultiplier), 3m).SetDisplay(nameof(StopMultiplier), "Wider deviation multiplier for a stop frozen at the entry signal.", "Parameters");
		_emaPeriod = Param<int>(nameof(EmaPeriod), 20).SetDisplay(nameof(EmaPeriod), "Close EMA period for the moving profit exit.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Population close band length.</summary>
	public int BollingerLength
	{
		get => _bollingerLength.Value;
		set => _bollingerLength.Value = value;
	}

	/// <summary>Positive entry-band deviation multiplier.</summary>
	public decimal EntryMultiplier
	{
		get => _entryMultiplier.Value;
		set => _entryMultiplier.Value = value;
	}

	/// <summary>Wider deviation multiplier for a stop frozen at the entry signal.</summary>
	public decimal StopMultiplier
	{
		get => _stopMultiplier.Value;
		set => _stopMultiplier.Value = value;
	}

	/// <summary>Close EMA period for the moving profit exit.</summary>
	public int EmaPeriod
	{
		get => _emaPeriod.Value;
		set => _emaPeriod.Value = value;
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
		_average = null;
		_deviation = null;
		_ema = null;
		_stopPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BollingerLength < 2 || EntryMultiplier <= 0m || StopMultiplier <= EntryMultiplier || EmaPeriod < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = BollingerLength };
		_deviation = new() { Length = BollingerLength };
		_ema = new() { Length = EmaPeriod };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _average);
			Plot(area, _ema);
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
		var mean = Read(_average, candle.ClosePrice, candle.OpenTime);
		var sd = Read(_deviation, candle.ClosePrice, candle.OpenTime);
		var ema = Read(_ema, candle.ClosePrice, candle.OpenTime);
		if (mean is not decimal center || sd is not decimal spread || ema is not decimal target || !CanTrade())
			return;

		if (Position != 0m)
		{
			var stopped = Position > 0m ? candle.LowPrice <= _stopPrice : candle.HighPrice >= _stopPrice;
			var profitable = Position > 0m ? candle.ClosePrice >= target : candle.ClosePrice <= target;
			if (stopped || profitable)
				MoveTo(0m);
			return;
		}
		if (spread <= 0m)
			return;
		if (candle.ClosePrice < center - EntryMultiplier * spread)
		{
			var stop = center - StopMultiplier * spread;
			if (candle.ClosePrice <= stop)
				return;
			_stopPrice = stop;
			MoveTo(Volume);
		}
		else if (candle.ClosePrice > center + EntryMultiplier * spread)
		{
			var stop = center + StopMultiplier * spread;
			if (candle.ClosePrice >= stop)
				return;
			_stopPrice = stop;
			MoveTo(-Volume);
		}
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
