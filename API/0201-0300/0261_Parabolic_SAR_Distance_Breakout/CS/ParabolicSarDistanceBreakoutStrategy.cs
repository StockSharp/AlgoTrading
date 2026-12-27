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

/// <summary>Parabolic Sar Distance Breakout strategy.</summary>
public class ParabolicSarDistanceBreakoutStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pAcceleration;
	private readonly StrategyParam<decimal> _pMaxAcceleration;
	private readonly StrategyParam<int> _pLookbackPeriod;
	private readonly StrategyParam<decimal> _pDeviationMultiplier;
	private readonly StrategyParam<DataType> _pCandleType;
	private ParabolicSar _line;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private readonly Queue<decimal> _samples = [];
	private readonly Queue<decimal> _negativeSamples = [];

	/// <summary>Initializes the strategy parameters.</summary>
	public ParabolicSarDistanceBreakoutStrategy()
	{
		_pAcceleration = Param(nameof(Acceleration), 0.02m)
			.SetGreaterThanZero()
			.SetDisplay("Acceleration", "Initial acceleration factor for Parabolic SAR", "Indicator Parameters")

			.SetOptimize(0.01m, 0.05m, 0.01m);
		_pMaxAcceleration = Param(nameof(MaxAcceleration), 0.2m)
			.SetGreaterThanZero()
			.SetDisplay("Max Acceleration", "Maximum acceleration factor for Parabolic SAR", "Indicator Parameters")

			.SetOptimize(0.1m, 0.5m, 0.1m);
		_pLookbackPeriod = Param(nameof(LookbackPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Lookback Period", "Period for statistical calculations", "Strategy Parameters")

			.SetOptimize(10, 50, 5);
		_pDeviationMultiplier = Param(nameof(DeviationMultiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Deviation Multiplier", "Standard deviation multiplier for breakout detection", "Strategy Parameters")

			.SetOptimize(1m, 3m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Acceleration.</summary>
	public decimal Acceleration
	{
		get => _pAcceleration.Value;
		set => _pAcceleration.Value = value;
	}

	/// <summary>Max Acceleration.</summary>
	public decimal MaxAcceleration
	{
		get => _pMaxAcceleration.Value;
		set => _pMaxAcceleration.Value = value;
	}

	/// <summary>Lookback Period.</summary>
	public int LookbackPeriod
	{
		get => _pLookbackPeriod.Value;
		set => _pLookbackPeriod.Value = value;
	}

	/// <summary>Deviation Multiplier.</summary>
	public decimal DeviationMultiplier
	{
		get => _pDeviationMultiplier.Value;
		set => _pDeviationMultiplier.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> Security is null ? [] : [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_samples.Clear();
		_negativeSamples.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_line = new ParabolicSar();
		_line.Acceleration = Acceleration;
		_line.AccelerationStep = .02m;
		_line.AccelerationMax = MaxAcceleration;
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _line);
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

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading()
		&& (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

	private void ApplyTarget(decimal target)
	{
		var delta = target - Position;
		if (delta > 0m)
			_pendingOrder = BuyMarket(delta);
		else if (delta < 0m)
			_pendingOrder = SellMarket(-delta);
	}

	private static decimal CandleValue(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(candle);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var indicatorValue = CandleValue(_line, candle);
		if (!_line.IsFormed)
			return;
		var line = indicatorValue;
		indicatorValue = candle.ClosePrice - line;
		var value = indicatorValue;
		_samples.Enqueue(Math.Max(value, 0m));
		if (_samples.Count > LookbackPeriod)
			_samples.Dequeue();
		_negativeSamples.Enqueue(Math.Max(-value, 0m));
		if (_negativeSamples.Count > LookbackPeriod)
			_negativeSamples.Dequeue();
		if (_samples.Count < LookbackPeriod)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var lower = mean - DeviationMultiplier * sd;
		var upper = mean + DeviationMultiplier * sd;
		var negativeMean = _negativeSamples.Average();
		var negativeSd = (decimal)Math.Sqrt((double)_negativeSamples.Average(v => (v - negativeMean) * (v - negativeMean)));
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? Math.Max(value, 0m) < mean : Math.Max(-value, 0m) < negativeMean)
			{
				ApplyTarget(0m);
			}
			return;
		}
		if (sd <= 0m && negativeSd <= 0m)
			return;
		var side = value > 0m && value > upper ? 1 : value < 0m && -value > negativeMean + DeviationMultiplier * negativeSd ? -1 : 0;
		if (side == 0)
			return;
		ApplyTarget(side * Volume);
	}
}
