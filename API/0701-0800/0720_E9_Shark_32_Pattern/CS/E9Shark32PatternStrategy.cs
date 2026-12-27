namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>E9 Shark 32 Pattern trading rules.</summary>
public class E9Shark32PatternStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<decimal> _stopLossLong;
	private readonly StrategyParam<decimal> _stopLossShort;
	private readonly StrategyParam<decimal> _targetMultiplier;
	private DateTime _lastTime;
	private Order _pending;
	private readonly List<ICandleMessage> _bars = [];
	private decimal _target;

	/// <summary>Initializes the strategy parameters.</summary>
	public E9Shark32PatternStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_stopLossLong = Param<decimal>(nameof(StopLossLong), 2m).SetDisplay(nameof(StopLossLong), "StopLossLong threshold.", "Parameters");
		_stopLossShort = Param<decimal>(nameof(StopLossShort), 2m).SetDisplay(nameof(StopLossShort), "StopLossShort threshold.", "Parameters");
		_targetMultiplier = Param<decimal>(nameof(TargetMultiplier), 1m).SetDisplay(nameof(TargetMultiplier), "TargetMultiplier threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>StopLossLong threshold.</summary>
	public decimal StopLossLong
	{
		get => _stopLossLong.Value;
		set => _stopLossLong.Value = value;
	}

	/// <summary>StopLossShort threshold.</summary>
	public decimal StopLossShort
	{
		get => _stopLossShort.Value;
		set => _stopLossShort.Value = value;
	}

	/// <summary>TargetMultiplier threshold.</summary>
	public decimal TargetMultiplier
	{
		get => _targetMultiplier.Value;
		set => _targetMultiplier.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_bars.Clear(); _target = 0m;
		_entryPrice = _filledPosition = _bestPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || StopLossLong <= 0m || StopLossShort <= 0m || TargetMultiplier <= 0m)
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
		_bars.Add(candle); if (_bars.Count > 4) _bars.RemoveAt(0);
		if (!CanTrade()) return;
		if (Position != 0m && (Risk(candle.ClosePrice, _entryPrice * (Position > 0m ? StopLossLong : StopLossShort) / 100m, 0m, 0m) || Position > 0m && candle.ClosePrice >= _target || Position < 0m && candle.ClosePrice <= _target)) { MoveTo(0m); return; }
		if (_bars.Count < 4 || Position != 0m) return;
		var first = _bars[0]; var second = _bars[1]; var third = _bars[2];
		if (second.HighPrice >= first.HighPrice || second.LowPrice <= first.LowPrice || third.HighPrice >= second.HighPrice || third.LowPrice <= second.LowPrice) return;
		var range = first.HighPrice - first.LowPrice;
		if (candle.ClosePrice > first.HighPrice) { _target = first.HighPrice + range * TargetMultiplier; MoveTo(Volume); }
		else if (candle.ClosePrice < first.LowPrice) { _target = first.LowPrice - range * TargetMultiplier; MoveTo(-Volume); }
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private decimal _entryPrice;
	private decimal _filledPosition;
	private decimal _bestPrice;

	private void TrackFill(Subscription subscription, MyTrade trade)
	{
		var current = Position;
		if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition)) _entryPrice = trade.Trade.Price;
		else if (Math.Abs(current) > Math.Abs(_filledPosition)) _entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
		if (current != 0m && (Math.Sign(current) != Math.Sign(_filledPosition) || Math.Abs(current) > Math.Abs(_filledPosition))) _bestPrice = _entryPrice;
		_filledPosition = current;
	}

	private bool Risk(decimal price, decimal stopDistance, decimal profitDistance, decimal trailingDistance)
	{
		if (Position == 0m) return false;
		var direction = Math.Sign(Position);
		_bestPrice = direction > 0 ? Math.Max(_bestPrice, price) : Math.Min(_bestPrice, price);
		return stopDistance > 0m && (price - _entryPrice) * direction <= -stopDistance
			|| profitDistance > 0m && (price - _entryPrice) * direction >= profitDistance
			|| trailingDistance > 0m && (_bestPrice - price) * direction >= trailingDistance;
	}

}
