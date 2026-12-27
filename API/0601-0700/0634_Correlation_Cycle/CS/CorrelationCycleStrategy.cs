namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Correlation Cycle Strategy</summary>
public class CorrelationCycleStrategy : Strategy
{
	private readonly StrategyParam<int> _period;
	private readonly StrategyParam<decimal> _marketStateThreshold;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private readonly Queue<decimal> _prices = new();

	/// <summary>Last formed phase angle in degrees, with decreasing-phase suppression.</summary>
	public double? CorrelationAngle { get; private set; }

	/// <summary>Initializes the strategy parameters.</summary>
	public CorrelationCycleStrategy()
	{
		_period = Param<int>(nameof(Period), 20).SetDisplay(nameof(Period), "Complete sine/cosine wavelength and correlation window.", "Parameters");
		_marketStateThreshold = Param<decimal>(nameof(MarketStateThreshold), 9m).SetDisplay(nameof(MarketStateThreshold), "Maximum circular phase-angle change in degrees for stable state.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Complete sine/cosine wavelength and correlation window.</summary>
	public int Period
	{
		get => _period.Value;
		set => _period.Value = value;
	}

	/// <summary>Maximum circular phase-angle change in degrees for stable state.</summary>
	public decimal MarketStateThreshold
	{
		get => _marketStateThreshold.Value;
		set => _marketStateThreshold.Value = value;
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
		_prices.Clear(); CorrelationAngle = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || Period < 4 || MarketStateThreshold <= 0m || MarketStateThreshold > 180m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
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
		_prices.Enqueue(candle.ClosePrice); while (_prices.Count > Period) _prices.Dequeue(); if (_prices.Count != Period) return;
		var x = _prices.Reverse().Select(v => (double)v).ToArray();
		var real = Pearson(x, i => Math.Cos(2 * Math.PI * i / Period)); var imaginary = Pearson(x, i => -Math.Sin(2 * Math.PI * i / Period));
		if (real is null || imaginary is null) { CorrelationAngle = null; return; }
		var angle = Math.Atan2(-imaginary.Value, real.Value) * 180 / Math.PI; var previous = CorrelationAngle;
		if (previous is double prior && angle < prior && prior - angle < 270) angle = prior;
		CorrelationAngle = angle;
		if (!CanTrade() || previous is not double old) return;
		var stable = Math.Abs(angle - old) < (double)MarketStateThreshold;
		MoveTo(stable && angle > 0 ? Volume : stable && angle < 0 ? -Volume : 0m);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private static double? Pearson(double[] values, Func<int, double> wave)
	{
		var reference = Enumerable.Range(0, values.Length).Select(wave).ToArray();
		var xm = values.Average(); var ym = reference.Average(); var xy = 0.0; var xx = 0.0; var yy = 0.0;
		for (var i = 0; i < values.Length; i++) { var x = values[i] - xm; var y = reference[i] - ym; xy += x * y; xx += x * x; yy += y * y; }
		return xx > 0 && yy > 0 ? Math.Clamp(xy / Math.Sqrt(xx * yy), -1, 1) : null;
	}

}
