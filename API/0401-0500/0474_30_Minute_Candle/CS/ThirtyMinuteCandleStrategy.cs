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

/// <summary>30 Minute Candle strategy.</summary>
public class ThirtyMinuteCandleStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<TimeSpan> _pCloseBefore;
	private MarketTimer _timer;
	private DateTime _window, _deadline, _lastMinute;
	private decimal _lastClose;
	private decimal? _previousClose;
	private int _minuteCount;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ThirtyMinuteCandleStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pCloseBefore = Param(nameof(CloseBefore), TimeSpan.FromMinutes(1)).SetDisplay("Close Before", "Close Before", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Close Before.</summary>
	public TimeSpan CloseBefore
	{
		get => _pCloseBefore.Value;
		set => _pCloseBefore.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> Security is null ? [] : [(Security, CandleType), (Security, TimeSpan.FromMinutes(1).TimeFrame())];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_timer?.Dispose();
		_timer = null;
		_window = _deadline = _lastMinute = default;
		_lastClose = 0m;
		_previousClose = null;
		_minuteCount = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (frame < TimeSpan.FromMinutes(2) || frame.Ticks % TimeSpan.FromMinutes(1).Ticks != 0 || CloseBefore <= TimeSpan.Zero || CloseBefore >= frame)
			throw new InvalidOperationException("A whole-minute candle frame and a positive exit lead smaller than that frame are required.");
		SubscribeCandles(TimeSpan.FromMinutes(1).TimeFrame()).Bind(ProcessMinute).Start();
		_timer = new MarketTimer(Connector, CheckExit).Interval(TimeSpan.FromSeconds(1)).Start();
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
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

	private static decimal CandleValue(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(candle);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private static decimal NumberValue(IIndicator indicator, decimal number, DateTime time)
	{
		var value = indicator.Process(number, time, true);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;

	}

	private void ProcessMinute(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastMinute)
			return;
		_lastMinute = candle.OpenTime;
		var frame = (TimeSpan)CandleType.Arg;
		var window = new DateTime(candle.OpenTime.Ticks / frame.Ticks * frame.Ticks, DateTimeKind.Utc);
		var isNew = window != _window;
		if (isNew)
		{
			_previousClose = _minuteCount == frame.TotalMinutes && _window.Add(frame) == window ? _lastClose : null;
			_window = window;
			_deadline = window.Add(frame).Subtract(CloseBefore);
			_minuteCount = 0;
		}
		_minuteCount++;
		_lastClose = candle.ClosePrice;
		if (isNew && candle.OpenTime == window && _previousClose is decimal previous && CanTrade && CurrentTime < _deadline)
		{
			if (candle.OpenPrice > previous && Position <= 0m)
				ApplyTarget(Volume);
			else if (candle.OpenPrice < previous && Position > 0m)
				ApplyTarget(-Volume);
		}
		CheckExit();
	}

	private void CheckExit()
	{
		if (_deadline != default && CurrentTime >= _deadline && Position != 0m && CanTrade)
			ApplyTarget(0m);
	}

	/// <inheritdoc />
	protected override void OnStopping()
	{
		_timer?.Dispose();
		_timer = null;
		base.OnStopping();
	}
}
