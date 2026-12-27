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

/// <summary>Bayesian Bbsma Oscillator strategy.</summary>
public class BayesianBbsmaOscillatorStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBbSmaPeriod;
	private readonly StrategyParam<decimal> _pBbStdDevMult;
	private readonly StrategyParam<int> _pAoFast;
	private readonly StrategyParam<int> _pAoSlow;
	private readonly StrategyParam<int> _pAcFast;
	private readonly StrategyParam<int> _pSmaPeriod;
	private readonly StrategyParam<int> _pBayesPeriod;
	private readonly StrategyParam<decimal> _pLowerThreshold;
	private readonly StrategyParam<int> _pJawLength;
	private readonly StrategyParam<bool> _pIsBwConfirmationEnabled;
	private readonly Queue<int[]> _conditions = new();
	private readonly Queue<decimal> _jawValues = new();
	private SimpleMovingAverage _acMean;
	private decimal? _previousAo, _previousAc, _previousUp, _previousDown, _previousPrime;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private SimpleMovingAverage _sma;
	private SimpleMovingAverage _aoFast;
	private SimpleMovingAverage _aoSlow;
	private SmoothedMovingAverage _jaw;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BayesianBbsmaOscillatorStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pBbSmaPeriod = Param(nameof(BbSmaPeriod), 20).SetGreaterThanZero()
.SetDisplay("BB SMA Period", "Bollinger Bands SMA period", "Bollinger Bands")

.SetOptimize(10, 30, 5);
		_pBbStdDevMult = Param(nameof(BbStdDevMult), 2.5m).SetDisplay("BB StdDev Mult", "Bollinger Bands standard deviation multiplier", "Bollinger Bands")

.SetOptimize(1m, 4m, 0.5m);
		_pAoFast = Param(nameof(AoFast), 5).SetGreaterThanZero()
.SetDisplay("AO Fast", "Fast period for Awesome Oscillator", "Oscillators");
		_pAoSlow = Param(nameof(AoSlow), 34).SetGreaterThanZero()
.SetDisplay("AO Slow", "Slow period for Awesome Oscillator", "Oscillators");
		_pAcFast = Param(nameof(AcFast), 5).SetGreaterThanZero()
.SetDisplay("AC Fast", "Smoothing period for Accelerator Oscillator", "Oscillators");
		_pSmaPeriod = Param(nameof(SmaPeriod), 20).SetGreaterThanZero()
.SetDisplay("SMA Period", "Simple moving average period", "General");
		_pBayesPeriod = Param(nameof(BayesPeriod), 20).SetGreaterThanZero()
.SetDisplay("Bayes Period", "Lookback period for probability calculation", "Bayesian");
		_pLowerThreshold = Param(nameof(LowerThreshold), 15m).SetDisplay("Lower Threshold", "Probability threshold (%)", "Bayesian");
		_pJawLength = Param(nameof(JawLength), 13).SetGreaterThanZero()
.SetDisplay("Jaw Length", "Alligator jaw SMA length", "Filters");
		_pIsBwConfirmationEnabled = Param(nameof(IsBwConfirmationEnabled), false).SetDisplay("Is Bw Confirmation Enabled", "Is Bw Confirmation Enabled", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Bb Sma Period.</summary>
	public int BbSmaPeriod
	{
		get => _pBbSmaPeriod.Value;
		set => _pBbSmaPeriod.Value = value;
	}

	/// <summary>Bb Std Dev Mult.</summary>
	public decimal BbStdDevMult
	{
		get => _pBbStdDevMult.Value;
		set => _pBbStdDevMult.Value = value;
	}

	/// <summary>Ao Fast.</summary>
	public int AoFast
	{
		get => _pAoFast.Value;
		set => _pAoFast.Value = value;
	}

	/// <summary>Ao Slow.</summary>
	public int AoSlow
	{
		get => _pAoSlow.Value;
		set => _pAoSlow.Value = value;
	}

	/// <summary>Ac Fast.</summary>
	public int AcFast
	{
		get => _pAcFast.Value;
		set => _pAcFast.Value = value;
	}

	/// <summary>Sma Period.</summary>
	public int SmaPeriod
	{
		get => _pSmaPeriod.Value;
		set => _pSmaPeriod.Value = value;
	}

	/// <summary>Bayes Period.</summary>
	public int BayesPeriod
	{
		get => _pBayesPeriod.Value;
		set => _pBayesPeriod.Value = value;
	}

	/// <summary>Lower Threshold.</summary>
	public decimal LowerThreshold
	{
		get => _pLowerThreshold.Value;
		set => _pLowerThreshold.Value = value;
	}

	/// <summary>Jaw Length.</summary>
	public int JawLength
	{
		get => _pJawLength.Value;
		set => _pJawLength.Value = value;
	}

	/// <summary>Is Bw Confirmation Enabled.</summary>
	public bool IsBwConfirmationEnabled
	{
		get => _pIsBwConfirmationEnabled.Value;
		set => _pIsBwConfirmationEnabled.Value = value;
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
		_conditions.Clear();
		_jawValues.Clear();
		_previousAo = _previousAc = _previousUp = _previousDown = _previousPrime = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new SimpleMovingAverage { Length = BbSmaPeriod };
		_deviation = new StandardDeviation { Length = BbSmaPeriod };
		_sma = new SimpleMovingAverage { Length = SmaPeriod };
		_aoFast = new SimpleMovingAverage { Length = AoFast };
		_aoSlow = new SimpleMovingAverage { Length = AoSlow };
		_jaw = new SmoothedMovingAverage { Length = JawLength };
		_acMean = new SimpleMovingAverage { Length = AcFast };
		if (BayesPeriod < 1 || LowerThreshold <= 0m || LowerThreshold >= 100m)
			throw new InvalidOperationException("A positive probability window and a threshold between zero and 100 are required.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _mean);
			Plot(area, _sma);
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

	private static decimal NumberValue(IIndicator indicator, decimal number, DateTime time)
	{
		var value = indicator.Process(number, time, true);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var mean = CandleValue(_mean, candle);
		var deviation = CandleValue(_deviation, candle);
		var sma = CandleValue(_sma, candle);
		var aoFast = NumberValue(_aoFast, (candle.HighPrice + candle.LowPrice) / 2m, candle.OpenTime);
		var aoSlow = NumberValue(_aoSlow, (candle.HighPrice + candle.LowPrice) / 2m, candle.OpenTime);
		var jaw = NumberValue(_jaw, (candle.HighPrice + candle.LowPrice) / 2m, candle.OpenTime);
		var ao = aoFast - aoSlow;
		var aoIsFormed = _aoFast.IsFormed && _aoSlow.IsFormed;
		var ac = aoIsFormed ? ao - NumberValue(_acMean, ao, candle.OpenTime) : 0m;
		var previousAo = _previousAo;
		var previousAc = _previousAc;
		if (aoIsFormed)
			_previousAo = ao;
		if (_acMean.IsFormed)
			_previousAc = ac;
		if (_jaw.IsFormed)
		{
			_jawValues.Enqueue(jaw);
			if (_jawValues.Count > 9)
				_jawValues.Dequeue();
		}
		if (!_mean.IsFormed || !_deviation.IsFormed || !_sma.IsFormed)
			return;
		var levels = new[] { mean + deviation * BbStdDevMult, mean, sma };
		_conditions.Enqueue(levels.Select(level => Math.Sign(candle.ClosePrice - level)).ToArray());
		if (_conditions.Count > BayesPeriod)
			_conditions.Dequeue();
		if (_conditions.Count < BayesPeriod || IsBwConfirmationEnabled && (previousAo is null || previousAc is null || _jawValues.Count < 9))
			return;
		var probability = CalculateProbability();
		if (probability is not { } current)
			return;
		var previousUp = _previousUp;
		var previousDown = _previousDown;
		var previousPrime = _previousPrime;
		_previousUp = current.up;
		_previousDown = current.down;
		_previousPrime = current.prime;
		if (previousUp is null)
			return;
		var threshold = LowerThreshold / 100m;
		var primeCross = previousPrime <= threshold && current.prime > threshold;
		var shiftedJaw = _jawValues.Count < 9 ? 0m : _jawValues.Peek();
		var bull = !IsBwConfirmationEnabled || ao > previousAo && ac > previousAc && candle.ClosePrice > shiftedJaw && candle.OpenPrice > shiftedJaw;
		var bear = !IsBwConfirmationEnabled || ao < previousAo && ac < previousAc && candle.ClosePrice < shiftedJaw && candle.OpenPrice < shiftedJaw;
		var isBuy = bull && (previousUp <= threshold && current.up > threshold || primeCross && current.up > current.down);
		var isSell = bear && (previousDown <= threshold && current.down > threshold || primeCross && current.down > current.up);
		if (!CanTrade)
			return;
		if (isBuy && Position <= 0m)
			ApplyTarget(Volume);
		else if (isSell && Position >= 0m)
			ApplyTarget(-Volume);
	}

	private (decimal up, decimal down, decimal prime)? CalculateProbability()
	{
		var above = new decimal[3];
		var below = new decimal[3];
		for (var index = 0; index < 3; index++)
		{
			var up = _conditions.Count(row => row[index] > 0);
			var down = _conditions.Count(row => row[index] < 0);
			if (up + down == 0)
				return null;
			above[index] = (decimal)up / (up + down);
			below[index] = (decimal)down / (up + down);
		}
		static decimal? Odds(decimal[] values)
		{
			var numerator = values.Aggregate(1m, (product, value) => product * value);
			var denominator = numerator + values.Aggregate(1m, (product, value) => product * (1m - value));
			return denominator == 0m ? null : numerator / denominator;
		}
		var upProbability = Odds(above);
		var downProbability = Odds(below);
		if (upProbability is null || downProbability is null)
			return null;
		var product = upProbability.Value * downProbability.Value;
		var divisor = product + (1m - upProbability.Value) * (1m - downProbability.Value);
		return (upProbability.Value, downProbability.Value, divisor == 0m ? 0m : product / divisor);
	}
}
