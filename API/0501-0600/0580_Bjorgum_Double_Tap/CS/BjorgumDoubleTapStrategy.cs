namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;
using Ecng.Common;
using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Trades confirmed double-top and double-bottom neckline crossings with frozen pattern-height risk levels.</summary>
public class BjorgumDoubleTapStrategy : Strategy
{
	private readonly StrategyParam<int> _pivotLength;
	private readonly StrategyParam<decimal> _pivotTolerancePercent;
	private readonly StrategyParam<decimal> _targetFib;
	private readonly StrategyParam<decimal> _stopLossFib;
	private readonly StrategyParam<DataType> _candleType;
	private readonly Queue<(decimal high, decimal low)> _window = new();
	private readonly List<Pivot> _pivots = new(3);
	private DateTime _lastTime;
	private decimal? _previousClose;
	private decimal _activeStop, _activeTarget;
	private int _index = -1, _usedPivot = -1;
	private Order _pending;

	/// <summary>Strict pivot confirmation requires this many bars on each side.</summary>
	public int PivotLength
	{
		get => _pivotLength.Value;
		set => _pivotLength.Value = value;
	}

	/// <summary>Maximum difference between the two extrema as a percentage of pattern height.</summary>
	public decimal PivotTolerancePercent
	{
		get => _pivotTolerancePercent.Value;
		set => _pivotTolerancePercent.Value = value;
	}

	/// <summary>Profit extension beyond the neckline as a percentage of pattern height.</summary>
	public decimal TargetFib
	{
		get => _targetFib.Value;
		set => _targetFib.Value = value;
	}

	/// <summary>Stop retracement from the outer pattern extreme toward the neckline.</summary>
	public decimal StopLossFib
	{
		get => _stopLossFib.Value;
		set => _stopLossFib.Value = value;
	}

	/// <summary>Finished source interval; risk exits use completed closes.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Initializes the strategy parameters.</summary>
	public BjorgumDoubleTapStrategy()
	{
		_pivotLength = Param<int>(nameof(PivotLength), 50).SetDisplay(nameof(PivotLength), "Strict pivot confirmation requires this many bars on each side.", "Parameters");
		_pivotTolerancePercent = Param<decimal>(nameof(PivotTolerancePercent), 15m).SetDisplay(nameof(PivotTolerancePercent), "Maximum difference between the two extrema as a percentage of pattern height.", "Parameters");
		_targetFib = Param<decimal>(nameof(TargetFib), 100m).SetDisplay(nameof(TargetFib), "Profit extension beyond the neckline as a percentage of pattern height.", "Parameters");
		_stopLossFib = Param<decimal>(nameof(StopLossFib), 0m).SetDisplay(nameof(StopLossFib), "Stop retracement from the outer pattern extreme toward the neckline.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source interval; risk exits use completed closes.", "Parameters");
		OrderRegistering += order => _pending = order;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_window.Clear(); _pivots.Clear();
		_lastTime = default; _previousClose = null; _activeStop = _activeTarget = 0m;
		_index = _usedPivot = -1; _pending = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (PivotLength < 1 || PivotTolerancePercent < 0m || TargetFib <= 0m || StopLossFib < 0m || StopLossFib > 100m
			|| CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("Positive pivot length, target and timeframe, nonnegative tolerance and a stop retracement in [0,100] are required.");
		base.OnStarted2(time);
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null) { DrawCandles(area, subscription); DrawOwnTrades(area); }
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return;
		_lastTime = candle.OpenTime;
		var before = _previousClose;
		_previousClose = candle.ClosePrice;
		_index++;
		_window.Enqueue((candle.HighPrice, candle.LowPrice));
		while (_window.Count > checked(2 * PivotLength + 1)) _window.Dequeue();
		if (_window.Count == 2 * PivotLength + 1)
		{
			var values = _window.ToArray();
			var center = values[PivotLength];
			var neighbors = values.Where((_, i) => i != PivotLength).ToArray();
			var low = neighbors.All(value => center.low < value.low);
			var high = neighbors.All(value => center.high > value.high);
			if (low != high) AddPivot(low ? PivotKind.Low : PivotKind.High, _index - PivotLength, low ? center.low : center.high);
		}
		if (!IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? candle.ClosePrice <= _activeStop || candle.ClosePrice >= _activeTarget
				: candle.ClosePrice >= _activeStop || candle.ClosePrice <= _activeTarget)
				MoveTo(0m);
			return;
		}
		if (_pivots.Count != 3 || before is not decimal previous) return;
		var first = _pivots[0]; var middle = _pivots[1]; var last = _pivots[2];
		if (first.Kind != last.Kind || first.Kind == middle.Kind || last.Index == _usedPivot) return;
		var isLong = first.Kind == PivotKind.Low;
		var edge = isLong ? Math.Min(first.Price, last.Price) : Math.Max(first.Price, last.Price);
		var height = Math.Abs(middle.Price - edge);
		if (height <= 0m || Math.Abs(first.Price - last.Price) / height * 100m > PivotTolerancePercent) return;
		var crossed = isLong ? previous <= middle.Price && candle.ClosePrice > middle.Price : previous >= middle.Price && candle.ClosePrice < middle.Price;
		if (!crossed) return;
		var sign = isLong ? 1m : -1m;
		var stop = edge + sign * height * StopLossFib / 100m;
		var target = middle.Price + sign * height * TargetFib / 100m;
		if ((target - candle.ClosePrice) * sign <= 0m || (candle.ClosePrice - stop) * sign <= 0m) return;
		_activeStop = stop; _activeTarget = target; _usedPivot = last.Index;
		MoveTo(sign * Volume);
	}

	private void AddPivot(PivotKind kind, int index, decimal price)
	{
		var pivot = new Pivot(kind, index, price);
		if (_pivots.Count == 0 || _pivots[^1].Kind != kind)
		{
			_pivots.Add(pivot);
			if (_pivots.Count > 3) _pivots.RemoveAt(0);
		}
		else if (kind == PivotKind.Low ? price < _pivots[^1].Price : price > _pivots[^1].Price)
			_pivots[^1] = pivot;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m) BuyMarket(change);
		else if (change < 0m) SellMarket(-change);
	}

	private enum PivotKind { Low, High }
	private readonly record struct Pivot(PivotKind Kind, int Index, decimal Price);
}
