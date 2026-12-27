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

/// <summary>Advanced Position Management strategy.</summary>
public class AdvancedPositionManagementStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastLength;
	private readonly StrategyParam<int> _pSlowLength;
	private readonly StrategyParam<decimal> _pTakeProfitPercent;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pTakeProfit2Percent;
	private readonly StrategyParam<decimal> _pTakeProfit3Percent;
	private readonly StrategyParam<decimal> _pFirstExitFraction;
	private readonly StrategyParam<decimal> _pSecondExitFraction;
	private readonly StrategyParam<decimal> _pTrailingPercent;
	private ExponentialMovingAverage _fast, _slow;
	private readonly Dictionary<Order, decimal> _recordedFills = new();
	private decimal? _previousDifference, _target;
	private decimal _initialQuantity, _peak;
	private int _stage, _cooldown;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AdvancedPositionManagementStrategy()
	{
		_pFastLength = Param(nameof(FastLength), 10).SetGreaterThanZero()
			.SetDisplay("Fast EMA Length", "Period of the fast EMA", "General");
		_pSlowLength = Param(nameof(SlowLength), 20).SetGreaterThanZero()
			.SetDisplay("Slow EMA Length", "Period of the slow EMA", "General");
		_pTakeProfitPercent = Param(nameof(TakeProfitPercent), 3m).SetGreaterThanZero()
			.SetDisplay("Take Profit %", "Take profit percentage", "Risk");
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m).SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		_pTakeProfit2Percent = Param(nameof(TakeProfit2Percent), 6m).SetDisplay("Take Profit2Percent", "Take Profit2Percent", "Strategy");
		_pTakeProfit3Percent = Param(nameof(TakeProfit3Percent), 9m).SetDisplay("Take Profit3Percent", "Take Profit3Percent", "Strategy");
		_pFirstExitFraction = Param(nameof(FirstExitFraction), 0.3333333333333333333333333333m).SetDisplay("First Exit Fraction", "First Exit Fraction", "Strategy");
		_pSecondExitFraction = Param(nameof(SecondExitFraction), 0.3333333333333333333333333333m).SetDisplay("Second Exit Fraction", "Second Exit Fraction", "Strategy");
		_pTrailingPercent = Param(nameof(TrailingPercent), 0m).SetDisplay("Trailing Percent", "Trailing Percent", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
		OrderRegistering += order => _recordedFills[order] = 0m;
		OrderReceived += (_, _) => ReconcileTarget();
		OwnTradeReceived += (_, fill) =>
		{
			_recordedFills.TryGetValue(fill.Order, out var quantity);
			_recordedFills[fill.Order] = quantity + fill.Trade.Volume;
			ReconcileTarget();
		};
	}

	/// <summary>Fast Length.</summary>
	public int FastLength
	{
		get => _pFastLength.Value;
		set => _pFastLength.Value = value;
	}

	/// <summary>Slow Length.</summary>
	public int SlowLength
	{
		get => _pSlowLength.Value;
		set => _pSlowLength.Value = value;
	}

	/// <summary>Take Profit Percent.</summary>
	public decimal TakeProfitPercent
	{
		get => _pTakeProfitPercent.Value;
		set => _pTakeProfitPercent.Value = value;
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Take Profit2Percent.</summary>
	public decimal TakeProfit2Percent
	{
		get => _pTakeProfit2Percent.Value;
		set => _pTakeProfit2Percent.Value = value;
	}

	/// <summary>Take Profit3Percent.</summary>
	public decimal TakeProfit3Percent
	{
		get => _pTakeProfit3Percent.Value;
		set => _pTakeProfit3Percent.Value = value;
	}

	/// <summary>First Exit Fraction.</summary>
	public decimal FirstExitFraction
	{
		get => _pFirstExitFraction.Value;
		set => _pFirstExitFraction.Value = value;
	}

	/// <summary>Second Exit Fraction.</summary>
	public decimal SecondExitFraction
	{
		get => _pSecondExitFraction.Value;
		set => _pSecondExitFraction.Value = value;
	}

	/// <summary>Trailing Percent.</summary>
	public decimal TrailingPercent
	{
		get => _pTrailingPercent.Value;
		set => _pTrailingPercent.Value = value;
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
		_fillPosition = _entryPrice = 0m;
		_lastTime = default;
		_pendingOrder = null;
		_recordedFills.Clear();
		_previousDifference = _target = null;
		_initialQuantity = _peak = 0m;
		_stage = _cooldown = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_fast = new ExponentialMovingAverage { Length = FastLength };
		_slow = new ExponentialMovingAverage { Length = SlowLength };
		var step = Security.VolumeStep ?? 1m;
		if (Volume < (Security.MinVolume ?? step) || Volume % step != 0m || Security.MaxVolume < (Security.MinVolume ?? step) || StopLossPercent <= 0m || TakeProfitPercent <= 0m || TakeProfit2Percent <= TakeProfitPercent || TakeProfit3Percent <= TakeProfit2Percent || FirstExitFraction < 0m || SecondExitFraction < 0m || FirstExitFraction + SecondExitFraction >= 1m || TrailingPercent < 0m || CooldownBars < 0)
			throw new InvalidOperationException("Invalid quantity, profit ladder, stop, exit fractions, trailing distance or cooldown.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _fast);
			Plot(area, _slow);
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

	private void RecordFill(MyTrade fill)
	{
		var change = fill.Order.Side == Sides.Buy ? fill.Trade.Volume : -fill.Trade.Volume;
		if (_fillPosition == 0m || Math.Sign(_fillPosition) == Math.Sign(change))
			_entryPrice = (_entryPrice * Math.Abs(_fillPosition) + fill.Trade.Price * Math.Abs(change)) / (Math.Abs(_fillPosition) + Math.Abs(change));
		else if (Math.Abs(change) > Math.Abs(_fillPosition))
			_entryPrice = fill.Trade.Price;
		_fillPosition += change;
		if (_fillPosition == 0m)
			_entryPrice = 0m;
	}

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading()
		&& (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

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
		var fast = CandleValue(_fast, candle);
		var slow = CandleValue(_slow, candle);
		if (!_fast.IsFormed || !_slow.IsFormed)
			return;
		var previous = _previousDifference;
		_previousDifference = fast - slow;
		// Keep the current order's receipt until synchronous registration callbacks have unwound.
		foreach (var order in _recordedFills.Keys.Where(order => !ReferenceEquals(order, _pendingOrder)
			&& order.State is OrderStates.Done or OrderStates.Failed
			&& _recordedFills[order] >= order.Volume - order.Balance).ToArray())
			_recordedFills.Remove(order);
		if (_cooldown > 0)
			_cooldown--;
		if (_target is not null)
		{
			ReconcileTarget();
			return;
		}
		if (!CanTrade)
			return;
		if (Position == 0m)
		{
			if (_cooldown > 0 || previous is null)
				return;
			var side = previous <= 0m && fast > slow ? 1 : previous >= 0m && fast < slow ? -1 : 0;
			if (side == 0)
				return;
			_stage = 0;
			_initialQuantity = Volume;
			_peak = candle.ClosePrice;
			_target = side * Volume;
			ReconcileTarget();
			return;
		}
		var sign = Math.Sign(Position);
		_peak = sign > 0 ? Math.Max(_peak, candle.ClosePrice) : Math.Min(_peak, candle.ClosePrice);
		var profit = sign * (candle.ClosePrice / _entryPrice - 1m) * 100m;
		var trailing = TrailingPercent > 0m && (sign > 0 ? candle.ClosePrice <= _peak * (1m - TrailingPercent / 100m) : candle.ClosePrice >= _peak * (1m + TrailingPercent / 100m));
		if (profit <= -StopLossPercent || trailing || profit >= TakeProfit3Percent)
		{
			_target = 0m;
			_cooldown = CooldownBars;
			ReconcileTarget();
			return;
		}
		var stage = profit >= TakeProfit2Percent ? 2 : profit >= TakeProfitPercent ? 1 : 0;
		if (stage <= _stage)
			return;
		_stage = stage;
		var step = Security.VolumeStep ?? 1m;
		var first = Math.Floor(_initialQuantity * FirstExitFraction / step) * step;
		var second = Math.Floor(_initialQuantity * SecondExitFraction / step) * step;
		_target = sign * (_initialQuantity - first - (stage >= 2 ? second : 0m));
		ReconcileTarget();
	}

	private void ReconcileTarget()
	{
		if (_target is not decimal target || !CanTrade)
			return;
		if (_pendingOrder is not null)
		{
			_recordedFills.TryGetValue(_pendingOrder, out var recorded);
			if (recorded < _pendingOrder.Volume - _pendingOrder.Balance)
				return;
		}
		var delta = target - Position;
		if (delta == 0m)
		{
			_target = null;
			return;
		}
		var step = Security.VolumeStep ?? 1m;
		var quantity = Math.Floor(Math.Min(Math.Abs(delta), Security.MaxVolume ?? decimal.MaxValue) / step) * step;
		if (quantity < (Security.MinVolume ?? step))
			throw new InvalidOperationException("The remaining target cannot be represented by a native order quantity.");
		_pendingOrder = delta > 0m ? BuyMarket(quantity) : SellMarket(quantity);
	}
}
