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
/// <summary>Strat Base strategy.</summary>
public class StratBaseStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pEmaLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<bool> _pIsLongEnabled;
	private readonly StrategyParam<bool> _pIsShortEnabled;
	private readonly StrategyParam<decimal> _pTakeProfitPercent;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private ExponentialMovingAverage _ema;
	private int _cooldown;
	private decimal? _previousEma;
	private decimal _previousClose;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public StratBaseStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pEmaLength = Param(nameof(EmaLength), 20).SetGreaterThanZero().SetDisplay("EMA Length", "EMA period", "Moving Averages");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pIsLongEnabled = Param(nameof(IsLongEnabled), true).SetDisplay("Is Long Enabled", "Is Long Enabled", "Strategy");
		_pIsShortEnabled = Param(nameof(IsShortEnabled), true).SetDisplay("Is Short Enabled", "Is Short Enabled", "Strategy");
		_pTakeProfitPercent = Param(nameof(TakeProfitPercent), 0m).SetDisplay("Take Profit Percent", "Take Profit Percent", "Strategy");
		_pStopLossPercent = Param(nameof(StopLossPercent), 0m).SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Ema Length.</summary>
	public int EmaLength { get => _pEmaLength.Value; set => _pEmaLength.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Is Long Enabled.</summary>
	public bool IsLongEnabled { get => _pIsLongEnabled.Value; set => _pIsLongEnabled.Value = value; }
	/// <summary>Is Short Enabled.</summary>
	public bool IsShortEnabled { get => _pIsShortEnabled.Value; set => _pIsShortEnabled.Value = value; }
	/// <summary>Take Profit Percent.</summary>
	public decimal TakeProfitPercent { get => _pTakeProfitPercent.Value; set => _pTakeProfitPercent.Value = value; }
	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent { get => _pStopLossPercent.Value; set => _pStopLossPercent.Value = value; }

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
		_ema = null;
		_cooldown = 0;
		_previousEma = null;
		_previousClose = 0m;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_ema = new ExponentialMovingAverage
		{
			Length = EmaLength
		};
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(TakeProfitPercent, UnitTypes.Percent), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
		foreach (var field in new[]
		{
			Level1Fields.BestBidPrice,
			Level1Fields.BestAskPrice
		}

		)
		{
			var quotes = new Subscription(DataType.Level1, Security);
			quotes.MarketData.BuildField = field;
			SubscribeLevel1(quotes).Start();
		}

		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _ema);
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
		var ema = CandleValue(_ema, candle);
		var previous = _previousEma;
		var close = _previousClose;
		_previousClose = candle.ClosePrice;
		if (_ema.IsFormed)
			_previousEma = ema;
		if (!_ema.IsFormed || previous is not decimal prior)
			return;
		var up = candle.ClosePrice > ema && close <= prior;
		var down = candle.ClosePrice < ema && close >= prior;
		TradeSignals(IsLongEnabled && up, IsShortEnabled && down, down, up);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		var direction = buy ? 1 : sell ? -1 : 0;
		if (!cooling && direction != 0 && Math.Sign(Position) != direction)
		{
			ApplyTarget(direction * Volume);
			_cooldown = CooldownBars;
			return;
		}

		if (Position > 0m && closeLong || Position < 0m && closeShort)
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
		}
	}
}
