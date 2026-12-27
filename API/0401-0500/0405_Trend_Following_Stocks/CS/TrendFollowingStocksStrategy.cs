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
/// <summary>Trend Following Stocks strategy.</summary>
public class TrendFollowingStocksStrategy : Strategy
{
	private readonly StrategyParam<int> _pAtrLen;
	private readonly StrategyParam<decimal> _pAtrMultiplier;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pMaLength;
	private AverageTrueRange _atr;
	private SimpleMovingAverage _ma;
	private int _cooldown;
	private decimal _bestClose;
	private decimal _previousClose;
	private int _previousSide;
	private DateTime _lastWeek;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public TrendFollowingStocksStrategy()
	{
		_pAtrLen = Param(nameof(AtrLen), 14).SetDisplay("ATR Length", "ATR period length", "Parameters");
		_pAtrMultiplier = Param(nameof(AtrMultiplier), 2.5m).SetDisplay("ATR Multiplier", "ATR multiplier for trailing stop", "Parameters");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pMaLength = Param(nameof(MaLength), 40).SetDisplay("Ma Length", "Ma Length", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Atr Len.</summary>
	public int AtrLen { get => _pAtrLen.Value; set => _pAtrLen.Value = value; }
	/// <summary>Atr Multiplier.</summary>
	public decimal AtrMultiplier { get => _pAtrMultiplier.Value; set => _pAtrMultiplier.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Ma Length.</summary>
	public int MaLength { get => _pMaLength.Value; set => _pMaLength.Value = value; }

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
		_atr = null;
		_ma = null;
		_cooldown = 0;
		_bestClose = _previousClose = 0m;
		_previousSide = 0;
		_lastWeek = default;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_atr = new AverageTrueRange
		{
			Length = AtrLen
		};
		_ma = new SimpleMovingAverage
		{
			Length = MaLength
		};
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
		var atr = CandleValue(_atr, candle);
		var ma = CandleValue(_ma, candle);
		if (!_atr.IsFormed || !_ma.IsFormed)
			return;
		var side = Math.Sign(Position);
		if (side != _previousSide)
			_bestClose = _previousClose > 0m ? _previousClose : candle.ClosePrice;
		_previousSide = side;
		_previousClose = candle.ClosePrice;
		if (side != 0)
			_bestClose = side > 0 ? Math.Max(_bestClose, candle.ClosePrice) : Math.Min(_bestClose, candle.ClosePrice);
		var week = candle.OpenTime.Date.AddDays(-((int)candle.OpenTime.DayOfWeek + 6) % 7);
		var rebalance = week != _lastWeek;
		_lastWeek = week;
		TradeSignals(rebalance && candle.ClosePrice > ma, rebalance && candle.ClosePrice < ma, candle.ClosePrice < ma || candle.ClosePrice <= _bestClose - AtrMultiplier * atr, candle.ClosePrice > ma || candle.ClosePrice >= _bestClose + AtrMultiplier * atr);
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
