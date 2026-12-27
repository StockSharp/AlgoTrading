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

/// <summary>Rsi 30 70 strategy.</summary>
public class Rsi3070Strategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<int> _pRsiOverbought;
	private readonly StrategyParam<int> _pRsiOversold;
	private readonly StrategyParam<int> _pCooldownBars;
	private RelativeStrengthIndex _indicator;
	private int _cooldown;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public Rsi3070Strategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pRsiLength = Param(nameof(RsiLength), 14).SetGreaterThanZero()
			.SetDisplay("RSI Length", "RSI calculation length", "RSI");
		_pRsiOverbought = Param(nameof(RsiOverbought), 70).SetDisplay("RSI Overbought", "Overbought level", "RSI");
		_pRsiOversold = Param(nameof(RsiOversold), 30).SetDisplay("RSI Oversold", "Oversold level", "RSI");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Rsi Length.</summary>
	public int RsiLength
	{
		get => _pRsiLength.Value;
		set => _pRsiLength.Value = value;
	}

	/// <summary>Rsi Overbought.</summary>
	public int RsiOverbought
	{
		get => _pRsiOverbought.Value;
		set => _pRsiOverbought.Value = value;
	}

	/// <summary>Rsi Oversold.</summary>
	public int RsiOversold
	{
		get => _pRsiOversold.Value;
		set => _pRsiOversold.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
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
		_indicator = null;
		_cooldown = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (RsiLength < 1 || CooldownBars < 0 || RsiOversold < 0 || RsiOverbought > 100 || RsiOversold >= RsiOverbought)
			throw new InvalidOperationException("Invalid indicator, entry, exit, or cooldown parameters.");
		_indicator = new RelativeStrengthIndex { Length = RsiLength };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(CreateChartArea(), _indicator);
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
		var value = CandleValue(_indicator, candle);
		if (!_indicator.IsFormed)
			return;
		var canEnter = _cooldown == 0;
		if (_cooldown > 0)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position > 0m && (value > RsiOverbought))
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
		}
		else if (Position == 0m && canEnter && (value < RsiOversold))
		{
			ApplyTarget(Volume);
			_cooldown = CooldownBars;
		}
	}

}
