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

/// <summary>Anands strategy.</summary>
public class AnandsStrategy : Strategy
{
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<bool> _pIsBreakoutStopEnabled;
	private readonly Queue<(decimal high, decimal low, decimal close)> _days = new();
	private DateTime _day;
	private decimal _dayHigh, _dayLow, _dayClose, _entryLow, _entryHigh;
	private int _dayCount, _expectedBars;
	private ICandleMessage _previous;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AnandsStrategy()
	{
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Trading");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame()).SetDisplay("Candle Type", "Trading timeframe", "General");
		_pIsBreakoutStopEnabled = Param(nameof(IsBreakoutStopEnabled), false).SetDisplay("Is Breakout Stop Enabled", "Is Breakout Stop Enabled", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Is Breakout Stop Enabled.</summary>
	public bool IsBreakoutStopEnabled
	{
		get => _pIsBreakoutStopEnabled.Value;
		set => _pIsBreakoutStopEnabled.Value = value;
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
		_lastTime = default;
		_pendingOrder = null;
		_cooldown = 0;
		_barIndex = -1;
		_entryIndex = -1;
		_peak = 0m;
		_days.Clear();
		_day = default;
		_dayHigh = _dayLow = _dayClose = _entryLow = _entryHigh = 0m;
		_dayCount = _expectedBars = 0;
		_previous = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		var signalFrame = (TimeSpan)CandleType.Arg;
		if (TimeSpan.FromDays(1).Ticks % signalFrame.Ticks != 0)
			throw new InvalidOperationException("The candle frame must divide a UTC day exactly.");
		_expectedBars = (int)(TimeSpan.FromDays(1).Ticks / signalFrame.Ticks);
		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_barIndex++;
		var date = candle.OpenTime.Date;
		if (date != _day)
		{
			if (_dayCount == _expectedBars)
			{
				_days.Enqueue((_dayHigh, _dayLow, _dayClose));
				if (_days.Count > 2)
					_days.Dequeue();
			}
			_day = date;
			_dayCount = 0;
		}
		_dayHigh = _dayCount == 0 ? candle.HighPrice : Math.Max(_dayHigh, candle.HighPrice);
		_dayLow = _dayCount == 0 ? candle.LowPrice : Math.Min(_dayLow, candle.LowPrice);
		_dayClose = candle.ClosePrice;
		_dayCount++;
		var previous = _previous;
		_previous = candle;
		if (_days.Count < 2 || previous is null)
			return;
		var days = _days.ToArray();
		var bias = days[1].close > days[0].high ? 1 : days[1].close < days[0].low ? -1 : 0;
		var isBuy = bias > 0 && candle.ClosePrice > previous.HighPrice;
		var isSell = bias < 0 && candle.ClosePrice < previous.LowPrice;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (IsBreakoutStopEnabled && candle.ClosePrice <= _entryLow || expired || isSell))
			target = 0m;
		if (Position < 0m && (IsBreakoutStopEnabled && candle.ClosePrice >= _entryHigh || expired || isBuy))
			target = 0m;
		if (canEnter)
		{
			if (isBuy && Position <= 0m)
				target = Volume;
			else if (isSell && Position >= 0m)
				target = -Volume;
		}
		if (target is decimal next && next != Position)
		{
			ApplyTarget(next);
			if (next != 0m)
			{
				_entryIndex = _barIndex;
				_peak = candle.ClosePrice;
				_entryLow = candle.LowPrice;
				_entryHigh = candle.HighPrice;
			}
			_cooldown = CooldownBars;
		}
	}

}
