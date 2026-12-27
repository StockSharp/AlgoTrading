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

/// <summary>Long-only band touches filtered by true double-smoothed SMI and MACD-histogram slopes in degrees.</summary>
public class BollingerBandTouchSmiMacdAngleStrategy : Strategy
{
	private readonly StrategyParam<int> _bollingerLength;
	private readonly StrategyParam<decimal> _bollingerMultiplier;
	private readonly StrategyParam<int> _smiLength;
	private readonly StrategyParam<int> _smiSignalLength;
	private readonly StrategyParam<int> _macdFast;
	private readonly StrategyParam<int> _macdSlow;
	private readonly StrategyParam<int> _macdSignal;
	private readonly StrategyParam<decimal> _smiAngleThreshold;
	private readonly StrategyParam<decimal> _macdAngleThreshold;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average;
	private StandardDeviation _deviation;
	private ExponentialMovingAverage _smiDistanceFirst, _smiDistanceSecond, _smiRangeFirst, _smiRangeSecond, _fast, _slow, _signal;
	private readonly Queue<(decimal high, decimal low)> _prices = new();
	private decimal? _previousSmi, _previousHistogram;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerBandTouchSmiMacdAngleStrategy()
	{
		_bollingerLength = Param<int>(nameof(BollingerLength), 20).SetDisplay(nameof(BollingerLength), "Population close band length.", "Parameters");
		_bollingerMultiplier = Param<decimal>(nameof(BollingerMultiplier), 2m).SetDisplay(nameof(BollingerMultiplier), "Positive population-deviation band multiplier.", "Parameters");
		_smiLength = Param<int>(nameof(SmiLength), 14).SetDisplay(nameof(SmiLength), "High-low range for the stochastic momentum index.", "Parameters");
		_smiSignalLength = Param<int>(nameof(SmiSignalLength), 3).SetDisplay(nameof(SmiSignalLength), "Each of the two EMA smoothing stages for SMI distance and range.", "Parameters");
		_macdFast = Param<int>(nameof(MacdFast), 12).SetDisplay(nameof(MacdFast), "Fast close EMA period of MACD.", "Parameters");
		_macdSlow = Param<int>(nameof(MacdSlow), 26).SetDisplay(nameof(MacdSlow), "Slow close EMA period of MACD.", "Parameters");
		_macdSignal = Param<int>(nameof(MacdSignal), 9).SetDisplay(nameof(MacdSignal), "EMA signal period; its difference from MACD forms the histogram.", "Parameters");
		_smiAngleThreshold = Param<decimal>(nameof(SmiAngleThreshold), 60m).SetDisplay(nameof(SmiAngleThreshold), "Exclusive positive upper bound on the SMI one-bar slope angle in degrees.", "Parameters");
		_macdAngleThreshold = Param<decimal>(nameof(MacdAngleThreshold), 50m).SetDisplay(nameof(MacdAngleThreshold), "Exclusive positive upper bound on the MACD-histogram one-bar slope angle in degrees.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromHours(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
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

	/// <summary>High-low range for the stochastic momentum index.</summary>
	public int SmiLength
	{
		get => _smiLength.Value;
		set => _smiLength.Value = value;
	}

	/// <summary>Each of the two EMA smoothing stages for SMI distance and range.</summary>
	public int SmiSignalLength
	{
		get => _smiSignalLength.Value;
		set => _smiSignalLength.Value = value;
	}

	/// <summary>Fast close EMA period of MACD.</summary>
	public int MacdFast
	{
		get => _macdFast.Value;
		set => _macdFast.Value = value;
	}

	/// <summary>Slow close EMA period of MACD.</summary>
	public int MacdSlow
	{
		get => _macdSlow.Value;
		set => _macdSlow.Value = value;
	}

	/// <summary>EMA signal period; its difference from MACD forms the histogram.</summary>
	public int MacdSignal
	{
		get => _macdSignal.Value;
		set => _macdSignal.Value = value;
	}

	/// <summary>Exclusive positive upper bound on the SMI one-bar slope angle in degrees.</summary>
	public decimal SmiAngleThreshold
	{
		get => _smiAngleThreshold.Value;
		set => _smiAngleThreshold.Value = value;
	}

	/// <summary>Exclusive positive upper bound on the MACD-histogram one-bar slope angle in degrees.</summary>
	public decimal MacdAngleThreshold
	{
		get => _macdAngleThreshold.Value;
		set => _macdAngleThreshold.Value = value;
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
		_smiDistanceFirst = _smiDistanceSecond = _smiRangeFirst = _smiRangeSecond = _fast = _slow = _signal = null;
		_prices.Clear();
		_previousSmi = _previousHistogram = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BollingerLength < 2 || BollingerMultiplier <= 0m || SmiLength < 2 || SmiSignalLength < 1 || MacdFast < 1 || MacdSlow <= MacdFast || MacdSignal < 1 || SmiAngleThreshold <= 0m || SmiAngleThreshold > 90m || MacdAngleThreshold <= 0m || MacdAngleThreshold > 90m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = BollingerLength };
		_deviation = new() { Length = BollingerLength };
		_smiDistanceFirst = new() { Length = SmiSignalLength };
		_smiDistanceSecond = new() { Length = SmiSignalLength };
		_smiRangeFirst = new() { Length = SmiSignalLength };
		_smiRangeSecond = new() { Length = SmiSignalLength };
		_fast = new() { Length = MacdFast };
		_slow = new() { Length = MacdSlow };
		_signal = new() { Length = MacdSignal };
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
		var mean = Read(_average, candle.ClosePrice, candle.OpenTime);
		var sd = Read(_deviation, candle.ClosePrice, candle.OpenTime);
		var fast = Read(_fast, candle.ClosePrice, candle.OpenTime);
		var slow = Read(_slow, candle.ClosePrice, candle.OpenTime);
		decimal? histogram = null;
		if (fast is decimal f && slow is decimal l)
		{
			var macd = f - l;
			var signal = Read(_signal, macd, candle.OpenTime);
			if (signal is decimal average)
				histogram = macd - average;
		}
		_prices.Enqueue((candle.HighPrice, candle.LowPrice));
		while (_prices.Count > SmiLength)
			_prices.Dequeue();
		decimal? smi = null;
		if (_prices.Count == SmiLength)
		{
			var high = _prices.Max(v => v.high);
			var low = _prices.Min(v => v.low);
			var distance = Read(_smiDistanceFirst, candle.ClosePrice - (high + low) / 2m, candle.OpenTime);
			var range = Read(_smiRangeFirst, high - low, candle.OpenTime);
			var doubleDistance = distance is decimal d ? Read(_smiDistanceSecond, d, candle.OpenTime) : null;
			var doubleRange = range is decimal r ? Read(_smiRangeSecond, r, candle.OpenTime) : null;
			if (doubleDistance is decimal numerator && doubleRange is decimal denominator)
				smi = denominator > 0m ? 200m * numerator / denominator : 0m;
		}
		var previousSmi = _previousSmi;
		var previousHistogram = _previousHistogram;
		_previousSmi = smi;
		_previousHistogram = histogram;
		if (mean is not decimal center || sd is not decimal spread || !CanTrade())
			return;

		if (Position > 0m)
		{
			if (candle.ClosePrice >= center + BollingerMultiplier * spread)
				MoveTo(0m);
			return;
		}
		if (Position != 0m || candle.ClosePrice > center - BollingerMultiplier * spread
			|| smi is not decimal value || previousSmi is not decimal oldSmi
			|| histogram is not decimal hist || previousHistogram is not decimal oldHistogram)
			return;
		var smiAngle = Math.Atan((double)(value - oldSmi)) * 180.0 / Math.PI;
		var macdAngle = Math.Atan((double)(hist - oldHistogram)) * 180.0 / Math.PI;
		if (smiAngle > 0 && smiAngle < (double)SmiAngleThreshold && macdAngle > 0 && macdAngle < (double)MacdAngleThreshold)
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
