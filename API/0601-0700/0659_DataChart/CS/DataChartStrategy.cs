namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Data Chart Strategy with finalized data and explicit inputs.</summary>
public class DataChartStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _displacementPeriod;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<int> _maxSamples;
	private readonly StrategyParam<UnitTypes> _normalization;
	private DateTime _lastTime;
	private AverageTrueRange _atr;
	private readonly Queue<decimal> _prices = new();
	private readonly List<decimal> _samples = [];

	/// <summary>Initializes the strategy parameters.</summary>
	public DataChartStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_displacementPeriod = Param<int>(nameof(DisplacementPeriod), 20).SetDisplay(nameof(DisplacementPeriod), "DisplacementPeriod calculation length.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 14).SetDisplay(nameof(AtrLength), "AtrLength calculation length.", "Parameters");
		_maxSamples = Param<int>(nameof(MaxSamples), 500).SetDisplay(nameof(MaxSamples), "MaxSamples calculation length.", "Parameters");
		_normalization = Param<UnitTypes>(nameof(Normalization), UnitTypes.Percent).SetDisplay(nameof(Normalization), "Percent displacement or ATR multiples (Absolute).", "Parameters");

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>DisplacementPeriod calculation length.</summary>
	public int DisplacementPeriod
	{
		get => _displacementPeriod.Value;
		set => _displacementPeriod.Value = value;
	}

	/// <summary>AtrLength calculation length.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>MaxSamples calculation length.</summary>
	public int MaxSamples
	{
		get => _maxSamples.Value;
		set => _maxSamples.Value = value;
	}

	/// <summary>Percent displacement or ATR multiples (Absolute).</summary>
	public UnitTypes Normalization
	{
		get => _normalization.Value;
		set => _normalization.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default; _atr = null; _prices.Clear(); _samples.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		ValidateParameters();
		base.OnStarted2(time);
		SubscribeCandles(CandleType).Bind(c => Evaluate(c)).Start();
	}

	/// <summary>Number of retained normalized displacements.</summary>
	public int SampleCount => _samples.Count;

	/// <summary>Gets a retained sample in chronological order.</summary>
	public decimal GetSample(int index) => _samples[index];

	/// <summary>Returns the normalized displacement; unformed, active and duplicate inputs return null.</summary>
	public decimal? Evaluate(ICandleMessage candle)
	{
		ValidateParameters();
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return null;
		_lastTime = candle.OpenTime; _atr ??= new AverageTrueRange { Length = AtrLength };
		var value = _atr.Process(new CandleIndicatorValue(_atr, candle));
		_prices.Enqueue(candle.ClosePrice); if (_prices.Count <= DisplacementPeriod) return null;
		var previous = _prices.Dequeue(); decimal normalized;
		if (Normalization == UnitTypes.Percent)
		{ if (previous <= 0m) return null; normalized = 100m * (candle.ClosePrice / previous - 1m); }
		else
		{ if (!_atr.IsFormed || value.IsEmpty || value.GetValue<decimal>() <= 0m) return null; normalized = (candle.ClosePrice - previous) / value.GetValue<decimal>(); }
		_samples.Add(normalized); while (_samples.Count > MaxSamples) _samples.RemoveAt(0);
		return normalized;
	}

	private void ValidateParameters()
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || DisplacementPeriod < 1 || AtrLength < 1 || MaxSamples < 1 || Normalization is not (UnitTypes.Percent or UnitTypes.Absolute))
			throw new InvalidOperationException("Positive periods, sample capacity and Percent or Absolute (ATR) normalization are required.");
	}
}
