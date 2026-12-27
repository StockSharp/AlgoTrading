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

/// <summary>Divergence Indicator Any Oscillator trading rules.</summary>
public class DivergenceIndicatorAnyOscillatorStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _pivotLeft;
	private readonly StrategyParam<int> _pivotRight;
	private readonly StrategyParam<int> _minRange;
	private readonly StrategyParam<int> _maxRange;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<bool> _isHiddenEnabled;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public DivergenceIndicatorAnyOscillatorStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_pivotLeft = Param<int>(nameof(PivotLeft), 5).SetDisplay(nameof(PivotLeft), "PivotLeft calculation length.", "Parameters");
		_pivotRight = Param<int>(nameof(PivotRight), 5).SetDisplay(nameof(PivotRight), "PivotRight calculation length.", "Parameters");
		_minRange = Param<int>(nameof(MinRange), 5).SetDisplay(nameof(MinRange), "MinRange calculation length.", "Parameters");
		_maxRange = Param<int>(nameof(MaxRange), 60).SetDisplay(nameof(MaxRange), "MaxRange calculation length.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "RsiLength calculation length.", "Parameters");
		_isHiddenEnabled = Param<bool>(nameof(IsHiddenEnabled), true).SetDisplay(nameof(IsHiddenEnabled), "IsHiddenEnabled switch.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>PivotLeft calculation length.</summary>
	public int PivotLeft
	{
		get => _pivotLeft.Value;
		set => _pivotLeft.Value = value;
	}

	/// <summary>PivotRight calculation length.</summary>
	public int PivotRight
	{
		get => _pivotRight.Value;
		set => _pivotRight.Value = value;
	}

	/// <summary>MinRange calculation length.</summary>
	public int MinRange
	{
		get => _minRange.Value;
		set => _minRange.Value = value;
	}

	/// <summary>MaxRange calculation length.</summary>
	public int MaxRange
	{
		get => _maxRange.Value;
		set => _maxRange.Value = value;
	}

	/// <summary>RsiLength calculation length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>IsHiddenEnabled switch.</summary>
	public bool IsHiddenEnabled
	{
		get => _isHiddenEnabled.Value;
		set => _isHiddenEnabled.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;

		_indicators.Clear();
		_pivots.Clear(); _lastLow = _lastHigh = null; _pivotIndex = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || PivotLeft < 1 || PivotRight < 1 || MinRange < 1 || MaxRange < MinRange || RsiLength < 1)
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
		var rsi = Rsi("rsi", RsiLength, candle.ClosePrice, candle.OpenTime); if (rsi is null) return;
		var direction = Divergence(candle, [rsi.Value], PivotLeft, PivotRight, MinRange, MaxRange, 1, IsHiddenEnabled);
		if (!CanTrade()) return;
		if (direction > 0 && Position <= 0m) MoveTo(Volume);
		else if (direction < 0 && Position >= 0m) MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>(null) : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private decimal? Rsi(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new RelativeStrengthIndex { Length = length }), value, time);

	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (!_indicators.TryGetValue(key, out var indicator)) _indicators.Add(key, indicator = create());
		return indicator;
	}

	private readonly List<(ICandleMessage candle, decimal[] values, int index)> _pivots = [];
	private (ICandleMessage candle, decimal[] values, int index)? _lastLow;
	private (ICandleMessage candle, decimal[] values, int index)? _lastHigh;
	private int _pivotIndex;

	private int Divergence(ICandleMessage candle, decimal[] values, int left, int right, int minRange, int maxRange, int confirmations, bool hidden)
	{
		_pivots.Add((candle, values, _pivotIndex++)); if (_pivots.Count > left + right + 1) _pivots.RemoveAt(0);
		if (_pivots.Count < left + right + 1) return 0;
		var p = _pivots[left]; var signal = 0;
		if (_pivots.Where((_, i) => i != left).All(b => b.candle.LowPrice > p.candle.LowPrice))
		{
			if (_lastLow is { } previous && p.index - previous.index >= minRange && p.index - previous.index <= maxRange)
			{
				var count = p.values.Where((v, i) => p.candle.LowPrice < previous.candle.LowPrice && v > previous.values[i] || hidden && p.candle.LowPrice > previous.candle.LowPrice && v < previous.values[i]).Count();
				if (count >= confirmations) signal = 1;
			}
			_lastLow = p;
		}
		if (_pivots.Where((_, i) => i != left).All(b => b.candle.HighPrice < p.candle.HighPrice))
		{
			if (_lastHigh is { } previous && p.index - previous.index >= minRange && p.index - previous.index <= maxRange)
			{
				var count = p.values.Where((v, i) => p.candle.HighPrice > previous.candle.HighPrice && v < previous.values[i] || hidden && p.candle.HighPrice < previous.candle.HighPrice && v > previous.values[i]).Count();
				if (count >= confirmations && signal == 0) signal = -1;
			}
			_lastHigh = p;
		}
		return signal;
	}

}
