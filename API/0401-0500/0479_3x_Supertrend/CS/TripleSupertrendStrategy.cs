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

/// <summary>3x Supertrend strategy.</summary>
public class TripleSupertrendStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pAtrPeriod1;
	private readonly StrategyParam<decimal> _pFactor1;
	private readonly StrategyParam<int> _pAtrPeriod2;
	private readonly StrategyParam<decimal> _pFactor2;
	private readonly StrategyParam<int> _pAtrPeriod3;
	private readonly StrategyParam<decimal> _pFactor3;
	private readonly StrategyParam<int> _pCooldownBars;
	private SuperTrend _first, _second, _third;
	private bool? _previousUp;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public TripleSupertrendStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pAtrPeriod1 = Param(nameof(AtrPeriod1), 11).SetDisplay("ATR1", "Fast ATR", "Supertrend");
		_pFactor1 = Param(nameof(Factor1), 1m).SetDisplay("Factor1", "Fast factor", "Supertrend");
		_pAtrPeriod2 = Param(nameof(AtrPeriod2), 12).SetDisplay("ATR2", "Medium ATR", "Supertrend");
		_pFactor2 = Param(nameof(Factor2), 2m).SetDisplay("Factor2", "Medium factor", "Supertrend");
		_pAtrPeriod3 = Param(nameof(AtrPeriod3), 13).SetDisplay("ATR3", "Slow ATR", "Supertrend");
		_pFactor3 = Param(nameof(Factor3), 3m).SetDisplay("Factor3", "Slow factor", "Supertrend");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Atr Period1.</summary>
	public int AtrPeriod1
	{
		get => _pAtrPeriod1.Value;
		set => _pAtrPeriod1.Value = value;
	}

	/// <summary>Factor1.</summary>
	public decimal Factor1
	{
		get => _pFactor1.Value;
		set => _pFactor1.Value = value;
	}

	/// <summary>Atr Period2.</summary>
	public int AtrPeriod2
	{
		get => _pAtrPeriod2.Value;
		set => _pAtrPeriod2.Value = value;
	}

	/// <summary>Factor2.</summary>
	public decimal Factor2
	{
		get => _pFactor2.Value;
		set => _pFactor2.Value = value;
	}

	/// <summary>Atr Period3.</summary>
	public int AtrPeriod3
	{
		get => _pAtrPeriod3.Value;
		set => _pAtrPeriod3.Value = value;
	}

	/// <summary>Factor3.</summary>
	public decimal Factor3
	{
		get => _pFactor3.Value;
		set => _pFactor3.Value = value;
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
		_previousUp = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_first = new SuperTrend { Length = AtrPeriod1, Multiplier = Factor1 };
		_second = new SuperTrend { Length = AtrPeriod2, Multiplier = Factor2 };
		_third = new SuperTrend { Length = AtrPeriod3, Multiplier = Factor3 };
		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _first);
			Plot(area, _second);
			Plot(area, _third);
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
		var first = (SuperTrendIndicatorValue)_first.Process(candle);
		var second = CandleValue(_second, candle);
		var third = CandleValue(_third, candle);
		var previous = _previousUp;
		_previousUp = _first.IsFormed ? first.IsUpTrend : null;
		if (previous is null || !_second.IsFormed || !_third.IsFormed)
			return;
		var line = first.ToDecimal();
		var isBuy = previous == false && first.IsUpTrend && candle.ClosePrice > line && candle.ClosePrice > second && candle.ClosePrice > third;
		var isSell = false;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (candle.ClosePrice < line && candle.ClosePrice < second && candle.ClosePrice < third || expired || isSell))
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
