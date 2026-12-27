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

/// <summary>Divergence For Many Indicators trading rules.</summary>
public class DivergenceForManyIndicatorsStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _rsiPeriod;
	private readonly StrategyParam<int> _macdFastPeriod;
	private readonly StrategyParam<int> _macdSlowPeriod;
	private readonly StrategyParam<int> _macdSignalPeriod;
	private readonly StrategyParam<int> _minDivergence;
	private readonly StrategyParam<int> _pivotLeft;
	private readonly StrategyParam<int> _pivotRight;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public DivergenceForManyIndicatorsStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_rsiPeriod = Param<int>(nameof(RsiPeriod), 14).SetDisplay(nameof(RsiPeriod), "RsiPeriod calculation length.", "Parameters");
		_macdFastPeriod = Param<int>(nameof(MacdFastPeriod), 12).SetDisplay(nameof(MacdFastPeriod), "MacdFastPeriod calculation length.", "Parameters");
		_macdSlowPeriod = Param<int>(nameof(MacdSlowPeriod), 26).SetDisplay(nameof(MacdSlowPeriod), "MacdSlowPeriod calculation length.", "Parameters");
		_macdSignalPeriod = Param<int>(nameof(MacdSignalPeriod), 9).SetDisplay(nameof(MacdSignalPeriod), "MacdSignalPeriod calculation length.", "Parameters");
		_minDivergence = Param<int>(nameof(MinDivergence), 2).SetDisplay(nameof(MinDivergence), "MinDivergence calculation length.", "Parameters");
		_pivotLeft = Param<int>(nameof(PivotLeft), 3).SetDisplay(nameof(PivotLeft), "PivotLeft calculation length.", "Parameters");
		_pivotRight = Param<int>(nameof(PivotRight), 3).SetDisplay(nameof(PivotRight), "PivotRight calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>RsiPeriod calculation length.</summary>
	public int RsiPeriod
	{
		get => _rsiPeriod.Value;
		set => _rsiPeriod.Value = value;
	}

	/// <summary>MacdFastPeriod calculation length.</summary>
	public int MacdFastPeriod
	{
		get => _macdFastPeriod.Value;
		set => _macdFastPeriod.Value = value;
	}

	/// <summary>MacdSlowPeriod calculation length.</summary>
	public int MacdSlowPeriod
	{
		get => _macdSlowPeriod.Value;
		set => _macdSlowPeriod.Value = value;
	}

	/// <summary>MacdSignalPeriod calculation length.</summary>
	public int MacdSignalPeriod
	{
		get => _macdSignalPeriod.Value;
		set => _macdSignalPeriod.Value = value;
	}

	/// <summary>MinDivergence calculation length.</summary>
	public int MinDivergence
	{
		get => _minDivergence.Value;
		set => _minDivergence.Value = value;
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
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || RsiPeriod < 1 || MacdFastPeriod < 1 || MacdSlowPeriod <= MacdFastPeriod || MacdSignalPeriod < 1 || PivotLeft < 1 || PivotRight < 1 || MinDivergence < 1 || MinDivergence > 2)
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
		var fast = Ema("macdFast", MacdFastPeriod, candle.ClosePrice, candle.OpenTime); var slow = Ema("macdSlow", MacdSlowPeriod, candle.ClosePrice, candle.OpenTime);
		var signalMa = fast is not null && slow is not null ? Ema("macdSignal", MacdSignalPeriod, fast.Value - slow.Value, candle.OpenTime) : null;
		var rsi = Rsi("rsi", RsiPeriod, candle.ClosePrice, candle.OpenTime);
		if (signalMa is null || rsi is null) return;
		var direction = Divergence(candle, [rsi.Value, fast.Value - slow.Value - signalMa.Value], PivotLeft, PivotRight, 1, int.MaxValue, MinDivergence, false);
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

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (!_indicators.TryGetValue(key, out var indicator)) _indicators.Add(key, indicator = create());
		return indicator;
	}

	private decimal? Rsi(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new RelativeStrengthIndex { Length = length }), value, time);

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
