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

/// <summary>Btc Trading Robot strategy.</summary>
public class BtcTradingRobotStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<decimal> _pTakeProfitPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBarsN;
	private readonly StrategyParam<decimal> _pTrailingPercent;
	private readonly StrategyParam<int> _pStartHour;
	private readonly StrategyParam<int> _pEndHour;
	private readonly Queue<(decimal high, decimal low)> _range = new();
	private decimal _peak;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BtcTradingRobotStrategy()
	{
		_pStopLossPercent = Param(nameof(StopLossPercent), 3m).SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop loss percent", "Risk");
		_pTakeProfitPercent = Param(nameof(TakeProfitPercent), 5m).SetGreaterThanZero()
			.SetDisplay("Take Profit %", "Take profit percent", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pBarsN = Param(nameof(BarsN), 20).SetDisplay("Bars N", "Bars N", "Strategy");
		_pTrailingPercent = Param(nameof(TrailingPercent), 2m).SetDisplay("Trailing Percent", "Trailing Percent", "Strategy");
		_pStartHour = Param(nameof(StartHour), 0).SetDisplay("Start Hour", "Start Hour", "Strategy");
		_pEndHour = Param(nameof(EndHour), 24).SetDisplay("End Hour", "End Hour", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
	}

	/// <summary>Take Profit Percent.</summary>
	public decimal TakeProfitPercent
	{
		get => _pTakeProfitPercent.Value;
		set => _pTakeProfitPercent.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Bars N.</summary>
	public int BarsN
	{
		get => _pBarsN.Value;
		set => _pBarsN.Value = value;
	}

	/// <summary>Trailing Percent.</summary>
	public decimal TrailingPercent
	{
		get => _pTrailingPercent.Value;
		set => _pTrailingPercent.Value = value;
	}

	/// <summary>Start Hour.</summary>
	public int StartHour
	{
		get => _pStartHour.Value;
		set => _pStartHour.Value = value;
	}

	/// <summary>End Hour.</summary>
	public int EndHour
	{
		get => _pEndHour.Value;
		set => _pEndHour.Value = value;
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
		_peak = 0m;
		_range.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (BarsN < 1 || StartHour < 0 || StartHour > 23 || EndHour < 1 || EndHour > 24 || StartHour == EndHour || StopLossPercent <= 0m || TakeProfitPercent <= 0m || TrailingPercent <= 0m)
			throw new InvalidOperationException("Invalid channel, session, or protection parameters.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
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

	private void ApplyTarget(decimal target)
	{
		var delta = target - Position;
		if (delta > 0m)
			_pendingOrder = BuyMarket(delta);
		else if (delta < 0m)
			_pendingOrder = SellMarket(-delta);
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var hasRange = _range.Count == BarsN;
		var upper = hasRange ? _range.Max(value => value.high) : 0m;
		var lower = hasRange ? _range.Min(value => value.low) : 0m;
		_range.Enqueue((candle.HighPrice, candle.LowPrice));
		if (_range.Count > BarsN)
			_range.Dequeue();
		if (!hasRange)
			return;
		var hour = candle.OpenTime.Hour;
		var inSession = StartHour < EndHour ? hour >= StartHour && hour < EndHour : hour >= StartHour || hour < EndHour;
		var isBuy = inSession && candle.ClosePrice > upper;
		var isSell = inSession && candle.ClosePrice < lower;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		else if (Position < 0m)
			_peak = Math.Min(_peak, candle.ClosePrice);
		decimal? target = null;
		if (Position > 0m && (candle.ClosePrice <= _entryPrice * (1m - StopLossPercent / 100m) || candle.ClosePrice >= _entryPrice * (1m + TakeProfitPercent / 100m) || candle.ClosePrice <= _peak * (1m - TrailingPercent / 100m) || isSell))
			target = 0m;
		if (Position < 0m && (candle.ClosePrice >= _entryPrice * (1m + StopLossPercent / 100m) || candle.ClosePrice <= _entryPrice * (1m - TakeProfitPercent / 100m) || candle.ClosePrice >= _peak * (1m + TrailingPercent / 100m) || isBuy))
			target = 0m;
		if (isBuy && Position <= 0m)
			target = Volume;
		else if (isSell && Position >= 0m)
			target = -Volume;
		if (target is decimal next && next != Position)
		{
			ApplyTarget(next);
			if (next != 0m)
				_peak = candle.ClosePrice;
		}
	}

}
