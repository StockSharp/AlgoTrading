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

/// <summary>Ema Macd Rsi strategy.</summary>
public class EmaMacdRsiStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pFastEmaLength;
	private readonly StrategyParam<int> _pSlowEmaLength;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<decimal> _pRsiBuyLevel;
	private readonly StrategyParam<decimal> _pRsiSellLevel;
	private readonly StrategyParam<int> _pCooldownBars;
	private ExponentialMovingAverage _macdFast, _macdSlow, _signal;
	private decimal? _previousDifference;
	private ExponentialMovingAverage _fast, _slow;
	private RelativeStrengthIndex _rsi;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public EmaMacdRsiStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pFastEmaLength = Param(nameof(FastEmaLength), 50).SetGreaterThanZero()
			.SetDisplay("Fast EMA", "Fast EMA length", "Indicators");
		_pSlowEmaLength = Param(nameof(SlowEmaLength), 200).SetGreaterThanZero()
			.SetDisplay("Slow EMA", "Slow EMA length", "Indicators");
		_pRsiLength = Param(nameof(RsiLength), 14).SetGreaterThanZero()
			.SetDisplay("RSI Length", "RSI period", "Indicators");
		_pRsiBuyLevel = Param(nameof(RsiBuyLevel), 45m).SetDisplay("RSI Buy Level", "Min RSI for buy", "Trading");
		_pRsiSellLevel = Param(nameof(RsiSellLevel), 55m).SetDisplay("RSI Sell Level", "Max RSI for sell", "Trading");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Fast Ema Length.</summary>
	public int FastEmaLength
	{
		get => _pFastEmaLength.Value;
		set => _pFastEmaLength.Value = value;
	}

	/// <summary>Slow Ema Length.</summary>
	public int SlowEmaLength
	{
		get => _pSlowEmaLength.Value;
		set => _pSlowEmaLength.Value = value;
	}

	/// <summary>Rsi Length.</summary>
	public int RsiLength
	{
		get => _pRsiLength.Value;
		set => _pRsiLength.Value = value;
	}

	/// <summary>Rsi Buy Level.</summary>
	public decimal RsiBuyLevel
	{
		get => _pRsiBuyLevel.Value;
		set => _pRsiBuyLevel.Value = value;
	}

	/// <summary>Rsi Sell Level.</summary>
	public decimal RsiSellLevel
	{
		get => _pRsiSellLevel.Value;
		set => _pRsiSellLevel.Value = value;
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
		_cooldown = 0;
		_barIndex = -1;
		_entryIndex = -1;
		_peak = 0m;
		_previousDifference = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_macdFast = new ExponentialMovingAverage { Length = 12 };
		_macdSlow = new ExponentialMovingAverage { Length = 26 };
		_signal = new ExponentialMovingAverage { Length = 9 };
		_fast = new ExponentialMovingAverage { Length = FastEmaLength };
		_slow = new ExponentialMovingAverage { Length = SlowEmaLength };
		_rsi = new RelativeStrengthIndex { Length = RsiLength };
		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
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
		_barIndex++;
		var fast = CandleValue(_fast, candle);
		var slow = CandleValue(_slow, candle);
		var rsi = CandleValue(_rsi, candle);
		var macd = CandleValue(_macdFast, candle) - CandleValue(_macdSlow, candle);
		if (!_macdFast.IsFormed || !_macdSlow.IsFormed)
			return;
		var signal = NumberValue(_signal, macd, candle.OpenTime);
		if (!_signal.IsFormed)
			return;
		var previous = _previousDifference;
		var difference = macd - signal;
		_previousDifference = difference;
		if (previous is null || !_slow.IsFormed || !_rsi.IsFormed)
			return;
		var isBuy = previous <= 0m && difference > 0m && fast > slow && rsi > RsiBuyLevel && rsi < 70m;
		var isSell = previous >= 0m && difference < 0m && fast < slow && rsi < RsiSellLevel && rsi > 30m;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (false || expired || isSell))
			target = 0m;
		if (Position < 0m && (false || expired || isBuy))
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

			}
			_cooldown = CooldownBars;
		}
	}

}
