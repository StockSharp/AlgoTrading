namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Daily Breakout Daily Shadow Strategy with finalized data and explicit inputs.</summary>
public class DailyBreakoutDailyShadowStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousOpen, _previousClose, _nextTarget;

	/// <summary>Initializes the strategy parameters.</summary>
	public DailyBreakoutDailyShadowStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, _) =>
		{
			if (Position != 0m || _nextTarget is not decimal target) return;
			_nextTarget = null; if (target != 0m) MoveTo(target);
		};
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousOpen = _previousClose = _nextTarget = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || frame != TimeSpan.FromDays(1))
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
		var oldOpen = _previousOpen; var oldClose = _previousClose;
		_previousOpen = candle.OpenPrice; _previousClose = candle.ClosePrice;
		if (oldOpen is not decimal open || oldClose is not decimal close || !CanTrade()) return;
		var high = Math.Max(open, close); var low = Math.Min(open, close);
		var target = candle.OpenPrice < high && candle.ClosePrice > high ? Volume : candle.OpenPrice > low && candle.ClosePrice < low ? -Volume : 0m;
		if (Position != 0m) { _nextTarget = target; MoveTo(0m); }
		else MoveTo(target);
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

}
