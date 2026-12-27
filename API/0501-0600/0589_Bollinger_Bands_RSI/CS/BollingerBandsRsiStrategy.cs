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

/// <summary>Long-only Bollinger mean reversion filtered by Wilder RSI with independent band and RSI-cross exits.</summary>
public class BollingerBandsRsiStrategy : Strategy
{
	private readonly StrategyParam<int> _bollingerLength;
	private readonly StrategyParam<decimal> _bollingerMultiplier;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<decimal> _oversold;
	private readonly StrategyParam<decimal> _overbought;
	private readonly StrategyParam<decimal> _rsiExitLevel;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average;
	private StandardDeviation _deviation;
	private RelativeStrengthIndex _rsi;
	private decimal? _previousRsi;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerBandsRsiStrategy()
	{
		_bollingerLength = Param<int>(nameof(BollingerLength), 20).SetDisplay(nameof(BollingerLength), "Population close band length.", "Parameters");
		_bollingerMultiplier = Param<decimal>(nameof(BollingerMultiplier), 2m).SetDisplay(nameof(BollingerMultiplier), "Positive population-deviation band multiplier.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "Wilder RSI close period.", "Parameters");
		_oversold = Param<decimal>(nameof(Oversold), 30m).SetDisplay(nameof(Oversold), "Exclusive RSI upper bound for a long entry.", "Parameters");
		_overbought = Param<decimal>(nameof(Overbought), 70m).SetDisplay(nameof(Overbought), "Exclusive RSI lower bound for an upper-band exit.", "Parameters");
		_rsiExitLevel = Param<decimal>(nameof(RsiExitLevel), 50m).SetDisplay(nameof(RsiExitLevel), "Upward RSI crossing closes the entire long; 100 prevents this crossing.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Population close band length.</summary>
	public int BollingerLength
	{
		get => _bollingerLength.Value;
		set => _bollingerLength.Value = value;
	}

	/// <summary>Positive population-deviation band multiplier.</summary>
	public decimal BollingerMultiplier
	{
		get => _bollingerMultiplier.Value;
		set => _bollingerMultiplier.Value = value;
	}

	/// <summary>Wilder RSI close period.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>Exclusive RSI upper bound for a long entry.</summary>
	public decimal Oversold
	{
		get => _oversold.Value;
		set => _oversold.Value = value;
	}

	/// <summary>Exclusive RSI lower bound for an upper-band exit.</summary>
	public decimal Overbought
	{
		get => _overbought.Value;
		set => _overbought.Value = value;
	}

	/// <summary>Upward RSI crossing closes the entire long; 100 prevents this crossing.</summary>
	public decimal RsiExitLevel
	{
		get => _rsiExitLevel.Value;
		set => _rsiExitLevel.Value = value;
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
		_rsi = null;
		_previousRsi = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BollingerLength < 2 || BollingerMultiplier <= 0m || RsiLength < 1 || Oversold < 0m || Overbought > 100m || Oversold >= Overbought || RsiExitLevel < 0m || RsiExitLevel > 100m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = BollingerLength };
		_deviation = new() { Length = BollingerLength };
		_rsi = new() { Length = RsiLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _average);
			Plot(CreateChartArea(), _rsi);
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
		var rsi = Read(_rsi, candle.ClosePrice, candle.OpenTime);
		var previous = _previousRsi;
		_previousRsi = rsi;
		if (mean is not decimal center || sd is not decimal spread || rsi is not decimal value || !CanTrade())
			return;

		if (Position > 0m)
		{
			if (previous is decimal old && old <= RsiExitLevel && value > RsiExitLevel
				|| candle.ClosePrice > center + BollingerMultiplier * spread && value > Overbought)
				MoveTo(0m);
		}
		else if (Position == 0m && candle.ClosePrice < center - BollingerMultiplier * spread && value < Oversold)
			MoveTo(Volume);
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
