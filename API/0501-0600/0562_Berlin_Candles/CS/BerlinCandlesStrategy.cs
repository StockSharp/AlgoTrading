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

/// <summary>Berlin Candles strategy.</summary>
public class BerlinCandlesStrategy : Strategy
{
	private readonly StrategyParam<int> _pSmoothing;
	private readonly StrategyParam<int> _pBaselinePeriod;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _open, _close;
	private readonly Queue<(decimal high, decimal low)> _range = new();
	private decimal? _haOpen, _haClose;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BerlinCandlesStrategy()
	{
		_pSmoothing = Param(nameof(Smoothing), 1).SetDisplay("Smoothing", "EMA smoothing for Berlin open", "Berlin")
			.SetOptimize(1, 10, 1);
		_pBaselinePeriod = Param(nameof(BaselinePeriod), 26).SetDisplay("Baseline Period", "Donchian baseline period", "Berlin")
			.SetOptimize(10, 50, 5);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Smoothing.</summary>
	public int Smoothing
	{
		get => _pSmoothing.Value;
		set => _pSmoothing.Value = value;
	}

	/// <summary>Baseline Period.</summary>
	public int BaselinePeriod
	{
		get => _pBaselinePeriod.Value;
		set => _pBaselinePeriod.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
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
		_range.Clear();
		_haOpen = _haClose = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_open = new ExponentialMovingAverage { Length = Smoothing };
		_close = new ExponentialMovingAverage { Length = Smoothing };
		if (BaselinePeriod < 1)
			throw new InvalidOperationException("A positive baseline period is required.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _open);
			Plot(area, _close);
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
		var haOpen = _haOpen is null ? (candle.OpenPrice + candle.ClosePrice) / 2m : (_haOpen.Value + _haClose.Value) / 2m;
		var haClose = (candle.OpenPrice + candle.HighPrice + candle.LowPrice + candle.ClosePrice) / 4m;
		_haOpen = haOpen;
		_haClose = haClose;
		var open = NumberValue(_open, haOpen, candle.OpenTime);
		var close = NumberValue(_close, haClose, candle.OpenTime);
		_range.Enqueue((candle.HighPrice, candle.LowPrice));
		if (_range.Count > BaselinePeriod)
			_range.Dequeue();
		if (_range.Count < BaselinePeriod || !_open.IsFormed)
			return;
		var middle = (_range.Max(value => value.high) + _range.Min(value => value.low)) / 2m;
		var isBuy = close > open && close > middle;
		var isSell = close < open && close < middle;
		if (!CanTrade)
			return;
		if (isBuy && Position <= 0m)
			ApplyTarget(Volume);
		else if (isSell && Position >= 0m)
			ApplyTarget(-Volume);
	}

}
