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

/// <summary>200 SMA Buffer strategy.</summary>
public class SmaBufferStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pSmaLength;
	private readonly StrategyParam<decimal> _pEntryPercent;
	private readonly StrategyParam<decimal> _pExitPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private SimpleMovingAverage _indicator;
	private int _cooldown;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public SmaBufferStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSmaLength = Param(nameof(SmaLength), 200).SetGreaterThanZero()
			.SetDisplay("SMA Length", "Period of the moving average", "Parameters");
		_pEntryPercent = Param(nameof(EntryPercent), 5m).SetDisplay("Entry %", "Percent above/below SMA to enter", "Parameters");
		_pExitPercent = Param(nameof(ExitPercent), 3m).SetDisplay("Exit %", "Percent toward SMA to exit", "Parameters");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Sma Length.</summary>
	public int SmaLength
	{
		get => _pSmaLength.Value;
		set => _pSmaLength.Value = value;
	}

	/// <summary>Entry Percent.</summary>
	public decimal EntryPercent
	{
		get => _pEntryPercent.Value;
		set => _pEntryPercent.Value = value;
	}

	/// <summary>Exit Percent.</summary>
	public decimal ExitPercent
	{
		get => _pExitPercent.Value;
		set => _pExitPercent.Value = value;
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
		if (SmaLength < 1 || CooldownBars < 0 || EntryPercent < 0m || ExitPercent < 0m || ExitPercent >= 100m)
			throw new InvalidOperationException("Invalid indicator, entry, exit, or cooldown parameters.");
		_indicator = new SimpleMovingAverage { Length = SmaLength };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _indicator);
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
		if (Position > 0m && (candle.ClosePrice < value * (1m - ExitPercent / 100m)))
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
		}
		else if (Position == 0m && canEnter && (candle.ClosePrice > value * (1m + EntryPercent / 100m)))
		{
			ApplyTarget(Volume);
			_cooldown = CooldownBars;
		}
	}

}
