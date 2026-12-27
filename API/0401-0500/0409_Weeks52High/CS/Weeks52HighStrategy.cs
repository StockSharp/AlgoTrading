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
/// <summary>Weeks52High strategy.</summary>
public class Weeks52HighStrategy : Strategy
{
	private readonly StrategyParam<int> _pHighPeriod;
	private readonly StrategyParam<decimal> _pExitRatio;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private int _cooldown;
	private decimal _bestClose;
	private decimal _previousClose;
	private int _previousSide;
	private readonly Queue<(decimal high, decimal low)> _range = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public Weeks52HighStrategy()
	{
		_pHighPeriod = Param(nameof(HighPeriod), 50).SetDisplay("High Period", "Rolling high lookback period", "Parameters");
		_pExitRatio = Param(nameof(ExitRatio), 0.92m).SetDisplay("Exit Ratio", "Exit when price/high drops below this", "Parameters");
		_pCooldownBars = Param(nameof(CooldownBars), 15).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>High Period.</summary>
	public int HighPeriod { get => _pHighPeriod.Value; set => _pHighPeriod.Value = value; }
	/// <summary>Exit Ratio.</summary>
	public decimal ExitRatio { get => _pExitRatio.Value; set => _pExitRatio.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }

	/// <inheritdoc/>
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => Security is null ? [] : [(Security, CandleType)];
	/// <inheritdoc/>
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
		_bestClose = _previousClose = 0m;
		_previousSide = 0;
		_range.Clear();
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (HighPeriod < 2 || ExitRatio <= 0m || ExitRatio >= 1m)
			throw new InvalidOperationException("A complete positive high window and a pullback ratio between zero and one are required.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
	}

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading() && (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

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
		var formed = _range.Count == HighPeriod;
		var high = formed ? _range.Max(b => b.high) : 0m;
		var low = formed ? _range.Min(b => b.low) : 0m;
		_range.Enqueue((candle.HighPrice, candle.LowPrice));
		if (_range.Count > HighPeriod)
			_range.Dequeue();
		if (!formed)
			return;
		var side = Math.Sign(Position);
		if (side != _previousSide)
			_bestClose = _previousClose > 0m ? _previousClose : candle.ClosePrice;
		_previousSide = side;
		_previousClose = candle.ClosePrice;
		if (side != 0)
			_bestClose = side > 0 ? Math.Max(_bestClose, candle.ClosePrice) : Math.Min(_bestClose, candle.ClosePrice);
		TradeSignals(candle.ClosePrice > high, false, candle.ClosePrice < low || candle.ClosePrice <= _bestClose * ExitRatio, false);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position > 0m && closeLong || Position < 0m && closeShort)
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
			return;
		}

		var direction = buy ? 1 : sell ? -1 : 0;
		if (!cooling && direction != 0 && Position == 0m)
		{
			ApplyTarget(direction * Volume);
			_cooldown = CooldownBars;
			return;
		}
	}
}
