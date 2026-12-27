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

/// <summary>Long-only confirmed price/RSI divergence with completed-hour confirmation and actual percent-stop protection.</summary>
public class BullishDivergenceShortTermLongTradeFinderStrategy : Strategy
{
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<int> _hourlyRsiLength;
	private readonly StrategyParam<int> _pivotLeft;
	private readonly StrategyParam<int> _pivotRight;
	private readonly StrategyParam<int> _minPivotBars;
	private readonly StrategyParam<int> _maxPivotBars;
	private readonly StrategyParam<decimal> _rsiBullConditionMin;
	private readonly StrategyParam<decimal> _rsiHourEntryThreshold;
	private readonly StrategyParam<decimal> _sellWhenRsi;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private readonly StrategyParam<DataType> _candleType;
	private RelativeStrengthIndex _rsi, _hourlyRsi;
	private readonly Queue<(decimal high, decimal low, decimal? rsi)> _window = new();
	private (int index, decimal price, decimal rsi)? _previousLow, _previousHigh;
	private DateTime _lastTime;
	private long _hourBucket = -1;
	private int _hourCount, _index = -1;
	private decimal? _hourValue;
	private Order _pending;

	/// <summary>Wilder RSI length on finished base closes.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>Wilder RSI length on fully completed UTC hours.</summary>
	public int HourlyRsiLength
	{
		get => _hourlyRsiLength.Value;
		set => _hourlyRsiLength.Value = value;
	}

	/// <summary>Strict pivot neighbors before the extremum.</summary>
	public int PivotLeft
	{
		get => _pivotLeft.Value;
		set => _pivotLeft.Value = value;
	}

	/// <summary>Finished confirmation bars after the extremum.</summary>
	public int PivotRight
	{
		get => _pivotRight.Value;
		set => _pivotRight.Value = value;
	}

	/// <summary>Inclusive minimum separation between same-kind confirmed pivots.</summary>
	public int MinPivotBars
	{
		get => _minPivotBars.Value;
		set => _minPivotBars.Value = value;
	}

	/// <summary>Inclusive maximum separation between same-kind confirmed pivots.</summary>
	public int MaxPivotBars
	{
		get => _maxPivotBars.Value;
		set => _maxPivotBars.Value = value;
	}

	/// <summary>Exclusive upper bound on the RSI of the confirmed lower pivot.</summary>
	public decimal RsiBullConditionMin
	{
		get => _rsiBullConditionMin.Value;
		set => _rsiBullConditionMin.Value = value;
	}

	/// <summary>Exclusive upper bound on the last fully completed hourly RSI.</summary>
	public decimal RsiHourEntryThreshold
	{
		get => _rsiHourEntryThreshold.Value;
		set => _rsiHourEntryThreshold.Value = value;
	}

	/// <summary>A held long exits when base RSI exceeds this level.</summary>
	public decimal SellWhenRsi
	{
		get => _sellWhenRsi.Value;
		set => _sellWhenRsi.Value = value;
	}

	/// <summary>Native percentage stop from actual filled entry; zero disables it.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <summary>Positive source interval dividing one hour.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Initializes the strategy parameters.</summary>
	public BullishDivergenceShortTermLongTradeFinderStrategy()
	{
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "Wilder RSI length on finished base closes.", "Parameters");
		_hourlyRsiLength = Param<int>(nameof(HourlyRsiLength), 14).SetDisplay(nameof(HourlyRsiLength), "Wilder RSI length on fully completed UTC hours.", "Parameters");
		_pivotLeft = Param<int>(nameof(PivotLeft), 2).SetDisplay(nameof(PivotLeft), "Strict pivot neighbors before the extremum.", "Parameters");
		_pivotRight = Param<int>(nameof(PivotRight), 2).SetDisplay(nameof(PivotRight), "Finished confirmation bars after the extremum.", "Parameters");
		_minPivotBars = Param<int>(nameof(MinPivotBars), 5).SetDisplay(nameof(MinPivotBars), "Inclusive minimum separation between same-kind confirmed pivots.", "Parameters");
		_maxPivotBars = Param<int>(nameof(MaxPivotBars), 50).SetDisplay(nameof(MaxPivotBars), "Inclusive maximum separation between same-kind confirmed pivots.", "Parameters");
		_rsiBullConditionMin = Param<decimal>(nameof(RsiBullConditionMin), 40m).SetDisplay(nameof(RsiBullConditionMin), "Exclusive upper bound on the RSI of the confirmed lower pivot.", "Parameters");
		_rsiHourEntryThreshold = Param<decimal>(nameof(RsiHourEntryThreshold), 40m).SetDisplay(nameof(RsiHourEntryThreshold), "Exclusive upper bound on the last fully completed hourly RSI.", "Parameters");
		_sellWhenRsi = Param<decimal>(nameof(SellWhenRsi), 70m).SetDisplay(nameof(SellWhenRsi), "A held long exits when base RSI exceeds this level.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 2m).SetDisplay(nameof(StopLossPercent), "Native percentage stop from actual filled entry; zero disables it.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Positive source interval dividing one hour.", "Parameters");
		OrderRegistering += order => _pending = order;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_rsi = _hourlyRsi = null; _window.Clear(); _previousLow = _previousHigh = null;
		_lastTime = default; _hourBucket = -1; _hourCount = 0; _index = -1; _hourValue = null; _pending = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (RsiLength <= 0 || HourlyRsiLength <= 0 || PivotLeft <= 0 || PivotRight <= 0
			|| MinPivotBars < 1 || MaxPivotBars < MinPivotBars || StopLossPercent < 0m
			|| RsiBullConditionMin < 0m || RsiBullConditionMin > 100m || RsiHourEntryThreshold < 0m || RsiHourEntryThreshold > 100m
			|| SellWhenRsi < 0m || SellWhenRsi > 100m
			|| CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || TimeSpan.FromHours(1).Ticks % frame.Ticks != 0)
			throw new InvalidOperationException("Positive RSI and pivot lengths, valid separations and RSI bounds, and an integral source interval dividing an hour are required.");
		_rsi = new RelativeStrengthIndex { Length = RsiLength };
		_hourlyRsi = new RelativeStrengthIndex { Length = HourlyRsiLength };
		base.OnStarted2(time);
		StartProtection(new Unit(), StopLossPercent > 0m ? StopLossPercent.Percents() : new Unit(), useMarketOrders: true);
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null) { DrawCandles(area, subscription); DrawIndicator(area, _rsi); DrawOwnTrades(area); }
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return;
		_lastTime = candle.OpenTime; _index++;
		var value = _rsi.Process(new DecimalIndicatorValue(_rsi, candle.ClosePrice, candle.OpenTime) { IsFinal = true });
		decimal? rsi = _rsi.IsFormed ? value.GetValue<decimal>() : null;
		var frame = (TimeSpan)CandleType.Arg;
		var hour = TimeSpan.FromHours(1);
		var bucket = candle.OpenTime.Ticks / hour.Ticks;
		if (_hourBucket != bucket) { _hourBucket = bucket; _hourCount = 0; }
		_hourCount++;
		if (_hourCount == hour.Ticks / frame.Ticks && candle.OpenTime.Add(frame).Ticks % hour.Ticks == 0)
		{
			var closedHour = _hourlyRsi.Process(new DecimalIndicatorValue(_hourlyRsi, candle.ClosePrice, candle.OpenTime) { IsFinal = true });
			if (_hourlyRsi.IsFormed) _hourValue = closedHour.GetValue<decimal>();
		}
		_window.Enqueue((candle.HighPrice, candle.LowPrice, rsi));
		while (_window.Count > checked(PivotLeft + PivotRight + 1)) _window.Dequeue();
		var bull = false; var bear = false;
		if (_window.Count == PivotLeft + PivotRight + 1)
		{
			var bars = _window.ToArray();
			var center = bars[PivotLeft];
			var centerIndex = _index - PivotRight;
			if (center.rsi is decimal pivotRsi)
			{
				var neighbors = bars.Where((_, i) => i != PivotLeft).ToArray();
				if (neighbors.All(bar => center.low < bar.low))
				{
					if (_previousLow is { } low)
					{
						var distance = centerIndex - low.index;
						bull = distance >= MinPivotBars && distance <= MaxPivotBars && center.low < low.price && pivotRsi > low.rsi
							&& pivotRsi < RsiBullConditionMin && candle.ClosePrice < low.price && _hourValue is decimal hourly && hourly < RsiHourEntryThreshold;
					}
					_previousLow = (centerIndex, center.low, pivotRsi);
				}
				if (neighbors.All(bar => center.high > bar.high))
				{
					if (_previousHigh is { } high)
					{
						var distance = centerIndex - high.index;
						bear = distance >= MinPivotBars && distance <= MaxPivotBars && center.high > high.price && pivotRsi < high.rsi;
					}
					_previousHigh = (centerIndex, center.high, pivotRsi);
				}
			}
		}
		if (!IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		if (Position > 0m && (rsi is decimal current && current > SellWhenRsi || bear)) MoveTo(0m);
		else if (Position == 0m && bull) MoveTo(Volume);
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m) BuyMarket(change);
		else if (change < 0m) SellMarket(-change);
	}
}
