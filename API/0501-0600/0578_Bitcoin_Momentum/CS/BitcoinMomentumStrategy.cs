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

/// <summary>Long-only momentum above a completed higher-timeframe EMA with a nonloosening prior-bar ATR trail.</summary>
public class BitcoinMomentumStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<DataType> _higherCandleType;
	private readonly StrategyParam<int> _emaLength;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<int> _trailStopLookback;
	private readonly StrategyParam<decimal> _trailStopMultiplier;
	private readonly StrategyParam<DateTime> _startTime;
	private readonly StrategyParam<DateTime> _endTime;
	private AverageTrueRange _atr;
	private ExponentialMovingAverage _higherEma;
	private readonly Queue<decimal> _highs = new();
	private DateTime _lastTime;
	private long _higherBucket = -1;
	private int _higherCount;
	private decimal? _higherValue, _previousAtr, _trailingStop;
	private Order _pending;

	/// <summary>Finished base interval used for price, ATR and higher-period completion.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Integral higher interval, aligned to complete UTC buckets.</summary>
	public DataType HigherCandleType
	{
		get => _higherCandleType.Value;
		set => _higherCandleType.Value = value;
	}

	/// <summary>EMA length in fully completed higher-timeframe closes.</summary>
	public int EmaLength
	{
		get => _emaLength.Value;
		set => _emaLength.Value = value;
	}

	/// <summary>Wilder ATR length on completed base candles.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>Base-candle high window for the trailing level.</summary>
	public int TrailStopLookback
	{
		get => _trailStopLookback.Value;
		set => _trailStopLookback.Value = value;
	}

	/// <summary>Positive ATR distance below the highest base-candle high.</summary>
	public decimal TrailStopMultiplier
	{
		get => _trailStopMultiplier.Value;
		set => _trailStopMultiplier.Value = value;
	}

	/// <summary>Inclusive UTC entry start.</summary>
	public DateTime StartTime
	{
		get => _startTime.Value;
		set => _startTime.Value = value;
	}

	/// <summary>Inclusive UTC entry end; open exposure is closed on the next completed candle.</summary>
	public DateTime EndTime
	{
		get => _endTime.Value;
		set => _endTime.Value = value;
	}

	/// <summary>Initializes the strategy parameters.</summary>
	public BitcoinMomentumStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished base interval used for price, ATR and higher-period completion.", "Parameters");
		_higherCandleType = Param<DataType>(nameof(HigherCandleType), TimeSpan.FromDays(7).TimeFrame()).SetDisplay(nameof(HigherCandleType), "Integral higher interval, aligned to complete UTC buckets.", "Parameters");
		_emaLength = Param<int>(nameof(EmaLength), 20).SetDisplay(nameof(EmaLength), "EMA length in fully completed higher-timeframe closes.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 5).SetDisplay(nameof(AtrLength), "Wilder ATR length on completed base candles.", "Parameters");
		_trailStopLookback = Param<int>(nameof(TrailStopLookback), 7).SetDisplay(nameof(TrailStopLookback), "Base-candle high window for the trailing level.", "Parameters");
		_trailStopMultiplier = Param<decimal>(nameof(TrailStopMultiplier), 0.2m).SetDisplay(nameof(TrailStopMultiplier), "Positive ATR distance below the highest base-candle high.", "Parameters");
		_startTime = Param<DateTime>(nameof(StartTime), new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay(nameof(StartTime), "Inclusive UTC entry start.", "Parameters");
		_endTime = Param<DateTime>(nameof(EndTime), new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay(nameof(EndTime), "Inclusive UTC entry end; open exposure is closed on the next completed candle.", "Parameters");
		OrderRegistering += order => _pending = order;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_atr = null; _higherEma = null; _highs.Clear();
		_lastTime = default; _higherBucket = -1; _higherCount = 0;
		_higherValue = _previousAtr = _trailingStop = null; _pending = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (EmaLength <= 0 || AtrLength <= 0 || TrailStopLookback <= 0 || TrailStopMultiplier <= 0m
			|| CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero
			|| HigherCandleType.Arg is not TimeSpan higher || higher <= frame || higher.Ticks % frame.Ticks != 0
			|| EndTime < StartTime || StartTime.Kind != DateTimeKind.Utc || EndTime.Kind != DateTimeKind.Utc)
			throw new InvalidOperationException("Positive periods, an integral higher timeframe and ordered UTC dates are required.");
		_atr = new AverageTrueRange { Length = AtrLength };
		_higherEma = new ExponentialMovingAverage { Length = EmaLength };
		base.OnStarted2(time);
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null) { DrawCandles(area, subscription); DrawIndicator(area, _atr); DrawOwnTrades(area); }
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return;
		_lastTime = candle.OpenTime;
		var beforeAtr = _previousAtr;
		var processed = _atr.Process(new CandleIndicatorValue(_atr, candle));
		_previousAtr = _atr.IsFormed ? processed.GetValue<decimal>() : null;
		_highs.Enqueue(candle.HighPrice);
		while (_highs.Count > TrailStopLookback) _highs.Dequeue();
		var frame = (TimeSpan)CandleType.Arg;
		var higher = (TimeSpan)HigherCandleType.Arg;
		var bucket = candle.OpenTime.Ticks / higher.Ticks;
		if (_higherBucket != bucket) { _higherBucket = bucket; _higherCount = 0; }
		_higherCount++;
		if (_higherCount == higher.Ticks / frame.Ticks && candle.OpenTime.Add(frame).Ticks % higher.Ticks == 0)
		{
			var value = _higherEma.Process(new DecimalIndicatorValue(_higherEma, candle.ClosePrice, candle.OpenTime) { IsFinal = true });
			if (_higherEma.IsFormed) _higherValue = value.GetValue<decimal>();
		}
		if (_previousAtr is not decimal range || _higherValue is not decimal average || _highs.Count != TrailStopLookback
			|| !IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		if (Position != 0m)
		{
			if (candle.OpenTime > EndTime || candle.ClosePrice < average
				|| _trailingStop is decimal oldStop && candle.ClosePrice <= oldStop)
			{
				MoveTo(0m); _trailingStop = null; return;
			}
			var candidate = _highs.Max() - TrailStopMultiplier * range;
			_trailingStop = Math.Max(_trailingStop ?? decimal.MinValue, candidate);
			return;
		}
		_trailingStop = null;
		var caution = candle.ClosePrice < candle.OpenPrice && beforeAtr is decimal oldAtr && range > oldAtr;
		if (candle.OpenTime >= StartTime && candle.OpenTime <= EndTime && candle.ClosePrice > average && range > 0m && !caution)
		{
			_trailingStop = _highs.Max() - TrailStopMultiplier * range;
			MoveTo(Volume);
		}
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m) BuyMarket(change);
		else if (change < 0m) SellMarket(-change);
	}
}
