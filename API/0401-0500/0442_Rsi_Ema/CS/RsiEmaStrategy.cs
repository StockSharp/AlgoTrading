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
/// <summary>Rsi Ema strategy.</summary>
public class RsiEmaStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<int> _pRsiOverbought;
	private readonly StrategyParam<int> _pRsiOversold;
	private readonly StrategyParam<int> _pMa1Length;
	private readonly StrategyParam<int> _pMa2Length;
	private readonly StrategyParam<int> _pCooldownBars;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private RelativeStrengthIndex _rsi;
	private int _cooldown;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public RsiEmaStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pRsiLength = Param(nameof(RsiLength), 14).SetGreaterThanZero().SetDisplay("RSI Length", "RSI calculation length", "RSI");
		_pRsiOverbought = Param(nameof(RsiOverbought), 70).SetDisplay("RSI Overbought", "RSI overbought level", "RSI");
		_pRsiOversold = Param(nameof(RsiOversold), 30).SetDisplay("RSI Oversold", "RSI oversold level", "RSI");
		_pMa1Length = Param(nameof(Ma1Length), 20).SetGreaterThanZero().SetDisplay("MA1 Length", "Fast EMA length", "Moving Averages");
		_pMa2Length = Param(nameof(Ma2Length), 50).SetGreaterThanZero().SetDisplay("MA2 Length", "Slow EMA length", "Moving Averages");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Rsi Length.</summary>
	public int RsiLength { get => _pRsiLength.Value; set => _pRsiLength.Value = value; }
	/// <summary>Rsi Overbought.</summary>
	public int RsiOverbought { get => _pRsiOverbought.Value; set => _pRsiOverbought.Value = value; }
	/// <summary>Rsi Oversold.</summary>
	public int RsiOversold { get => _pRsiOversold.Value; set => _pRsiOversold.Value = value; }
	/// <summary>Ma1Length.</summary>
	public int Ma1Length { get => _pMa1Length.Value; set => _pMa1Length.Value = value; }
	/// <summary>Ma2Length.</summary>
	public int Ma2Length { get => _pMa2Length.Value; set => _pMa2Length.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }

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
		_fast = null;
		_slow = null;
		_rsi = null;
		_cooldown = 0;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_fast = new ExponentialMovingAverage
		{
			Length = Ma1Length
		};
		_slow = new ExponentialMovingAverage
		{
			Length = Ma2Length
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
			Plot(area, _fast);
			Plot(area, _slow);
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
		var fast = CandleValue(_fast, candle);
		var slow = CandleValue(_slow, candle);
		var rsi = CandleValue(_rsi, candle);
		if (!_fast.IsFormed || !_slow.IsFormed || !_rsi.IsFormed)
			return;
		TradeSignals(rsi < RsiOversold && fast > slow, rsi > RsiOverbought && fast > slow, rsi > RsiOverbought, rsi < RsiOversold);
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
