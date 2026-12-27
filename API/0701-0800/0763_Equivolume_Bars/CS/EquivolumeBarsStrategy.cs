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

/// <summary>Equivolume Bars strategy.</summary>
public class EquivolumeBarsStrategy : Strategy
{
	private readonly StrategyParam<int> _pLookback;
	private readonly StrategyParam<decimal> _pVolumeThreshold;
	private readonly StrategyParam<DataType> _pCandleType;

	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;

	/// <summary>Initializes the strategy parameters.</summary>
	public EquivolumeBarsStrategy()
	{
		_pLookback = Param(nameof(Lookback), 20).SetGreaterThanZero()
			.SetDisplay("Lookback", "Lookback", "Strategy");
		_pVolumeThreshold = Param(nameof(VolumeThreshold), 0.1m)
			.SetDisplay("Volume Threshold", "Volume Threshold", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame())
			.SetDisplay("Candle Type", "Candle Type", "Strategy");
	}

	/// <summary>Lookback.</summary>
	public int Lookback
	{
		get => _pLookback.Value;
		set => _pLookback.Value = value;
	}

	/// <summary>Volume Threshold.</summary>
	public decimal VolumeThreshold
	{
		get => _pVolumeThreshold.Value;
		set => _pVolumeThreshold.Value = value;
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
		_bars.Clear();
		_lastTime = default;
		_pendingOrder = null;
		_capacity = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_capacity = Math.Max(8, new[] { Lookback }.Max() * 3 + 8);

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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_bars.Add(candle);
		if (_bars.Count > _capacity)
			_bars.RemoveAt(0);
		if (_bars.Count <= Lookback || !CanTrade)
			return;
		var sum = _bars.Skip(_bars.Count - Lookback - 1).Take(Lookback).Sum(b => b.TotalVolume);
		var ratio = sum > 0m ? candle.TotalVolume / sum : 0m;
		if (Position != 0m)
		{
			if (ratio < VolumeThreshold || Position > 0m && candle.ClosePrice < candle.OpenPrice || Position < 0m && candle.ClosePrice > candle.OpenPrice)
				ApplyTarget(0m);
			return;
		}
		if (ratio > VolumeThreshold)
		{
			var side = Math.Sign(candle.ClosePrice - candle.OpenPrice);
			if (side != 0)
				ApplyTarget(side * Volume);
		}
	}
}
