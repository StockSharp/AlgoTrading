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
/// <summary>Tendency Ema Rsi strategy.</summary>
public class TendencyEmaRsiStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<int> _pEmaALength;
	private readonly StrategyParam<int> _pEmaBLength;
	private readonly StrategyParam<int> _pEmaCLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<bool> _pIsLongEnabled;
	private readonly StrategyParam<bool> _pIsShortEnabled;
	private readonly StrategyParam<int> _pProfitBars;
	private ExponentialMovingAverage _a;
	private ExponentialMovingAverage _b;
	private ExponentialMovingAverage _c;
	private RelativeStrengthIndex _rsi;
	private int _cooldown;
	private decimal _entryPrice;
	private decimal _filledPosition;
	private decimal? _previousA, _previousB;
	private int _holdingBars;
	private int _positionSign;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public TendencyEmaRsiStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pRsiLength = Param(nameof(RsiLength), 14).SetGreaterThanZero().SetDisplay("RSI Length", "RSI calculation length", "RSI");
		_pEmaALength = Param(nameof(EmaALength), 10).SetGreaterThanZero().SetDisplay("EMA A Length", "Fast EMA length", "Moving Averages");
		_pEmaBLength = Param(nameof(EmaBLength), 20).SetGreaterThanZero().SetDisplay("EMA B Length", "Medium EMA length", "Moving Averages");
		_pEmaCLength = Param(nameof(EmaCLength), 100).SetGreaterThanZero().SetDisplay("EMA C Length", "Slow/Trend EMA length", "Moving Averages");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pIsLongEnabled = Param(nameof(IsLongEnabled), true).SetDisplay("Is Long Enabled", "Is Long Enabled", "Strategy");
		_pIsShortEnabled = Param(nameof(IsShortEnabled), false).SetDisplay("Is Short Enabled", "Is Short Enabled", "Strategy");
		_pProfitBars = Param(nameof(ProfitBars), 0).SetDisplay("Profit Bars", "Optional profitable holding-bar exit; zero disables it", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, t) =>
		{
			var signed = t.Order.Side == Sides.Buy ? t.Trade.Volume : -t.Trade.Volume;
			if (_filledPosition == 0m || Math.Sign(_filledPosition + signed) != Math.Sign(_filledPosition))
				_entryPrice = t.Trade.Price;
			else if (Math.Sign(signed) == Math.Sign(_filledPosition))
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + t.Trade.Price * t.Trade.Volume) / (Math.Abs(_filledPosition) + t.Trade.Volume);
			_filledPosition += signed;
			if (_filledPosition == 0m)
				_entryPrice = 0m;
		};
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Rsi Length.</summary>
	public int RsiLength { get => _pRsiLength.Value; set => _pRsiLength.Value = value; }
	/// <summary>Ema ALength.</summary>
	public int EmaALength { get => _pEmaALength.Value; set => _pEmaALength.Value = value; }
	/// <summary>Ema BLength.</summary>
	public int EmaBLength { get => _pEmaBLength.Value; set => _pEmaBLength.Value = value; }
	/// <summary>Ema CLength.</summary>
	public int EmaCLength { get => _pEmaCLength.Value; set => _pEmaCLength.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Is Long Enabled.</summary>
	public bool IsLongEnabled { get => _pIsLongEnabled.Value; set => _pIsLongEnabled.Value = value; }
	/// <summary>Is Short Enabled.</summary>
	public bool IsShortEnabled { get => _pIsShortEnabled.Value; set => _pIsShortEnabled.Value = value; }
	/// <summary>Profit Bars.</summary>
	public int ProfitBars { get => _pProfitBars.Value; set => _pProfitBars.Value = value; }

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
		_a = null;
		_b = null;
		_c = null;
		_rsi = null;
		_cooldown = 0;
		_entryPrice = _filledPosition = 0m;
		_previousA = _previousB = null;
		_holdingBars = _positionSign = 0;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_a = new ExponentialMovingAverage
		{
			Length = EmaALength
		};
		_b = new ExponentialMovingAverage
		{
			Length = EmaBLength
		};
		_c = new ExponentialMovingAverage
		{
			Length = EmaCLength
		};
		_rsi = new RelativeStrengthIndex
		{
			Length = RsiLength
		};
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _a);
			Plot(area, _b);
			Plot(area, _c);
			Plot(CreateChartArea(), _rsi);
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
		var a = CandleValue(_a, candle);
		var b = CandleValue(_b, candle);
		var c = CandleValue(_c, candle);
		var rsi = CandleValue(_rsi, candle);
		var pa = _previousA;
		var pb = _previousB;
		if (_a.IsFormed)
			_previousA = a;
		if (_b.IsFormed)
			_previousB = b;
		if (!_a.IsFormed || !_b.IsFormed || !_c.IsFormed || !_rsi.IsFormed || pa is not decimal priorA || pb is not decimal priorB)
			return;
		var side = Math.Sign(Position);
		if (side != _positionSign)
			_holdingBars = 0;
		_positionSign = side;
		if (side != 0)
			_holdingBars++;
		var profitable = ProfitBars > 0 && _holdingBars >= ProfitBars && _entryPrice > 0m && (candle.ClosePrice - _entryPrice) * side > 0m;
		TradeSignals(IsLongEnabled && a > b && priorA <= priorB && a > c && b > c && candle.ClosePrice > candle.OpenPrice, IsShortEnabled && a < b && priorA >= priorB && a < c && b < c && candle.ClosePrice < candle.OpenPrice, rsi > 70m || profitable, rsi < 30m || profitable);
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
