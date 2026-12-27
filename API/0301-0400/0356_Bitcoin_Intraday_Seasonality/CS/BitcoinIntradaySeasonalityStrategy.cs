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

/// <summary>Bitcoin Intraday Seasonality strategy.</summary>
public class BitcoinIntradaySeasonalityStrategy : Strategy
{
	private readonly StrategyParam<int[]> _pHoursLong;
	private readonly StrategyParam<decimal> _pMinTradeUsd;
	private readonly StrategyParam<DataType> _pCandleType;

	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BitcoinIntradaySeasonalityStrategy()
	{
		_pHoursLong = Param(nameof(HoursLong), new[] { 0, 1, 2, 3 })
			.SetDisplay("Long Hours", "UTC hours when the strategy stays long", "General");
		_pMinTradeUsd = Param(nameof(MinTradeUsd), 200m)
			.SetGreaterThanZero()
			.SetDisplay("Min Trade USD", "Minimum order value in USD", "Trading");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromHours(1).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Hours Long.</summary>
	public int[] HoursLong
	{
		get => _pHoursLong.Value;
		set => _pHoursLong.Value = value;
	}

	/// <summary>Min Trade Usd.</summary>
	public decimal MinTradeUsd
	{
		get => _pMinTradeUsd.Value;
		set => _pMinTradeUsd.Value = value;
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

	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (HoursLong is null || HoursLong.Length == 0 || HoursLong.Any(h => h < 0 || h > 23)
			|| Security.VolumeStep is not > 0m || Security.MinVolume is not > 0m)
			throw new InvalidOperationException("HoursLong must contain UTC hours 0..23 and volume metadata must be positive.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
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
		if (!CanTrade || candle.ClosePrice <= 0m)
			return;
		var hour = candle.CloseTime.AddTicks(1).Hour;
		var equity = Math.Max(Portfolio.CurrentValue ?? 0m, 0m);
		var step = Security.VolumeStep.Value;
		var target = HoursLong.Contains(hour) ? Math.Floor(equity / candle.ClosePrice / step) * step : 0m;
		var difference = target - Position;
		if (target != 0m && (Math.Abs(difference) * candle.ClosePrice < MinTradeUsd || Math.Abs(difference) < Security.MinVolume.Value))
			return;
		ApplyTarget(target);
	}

}
