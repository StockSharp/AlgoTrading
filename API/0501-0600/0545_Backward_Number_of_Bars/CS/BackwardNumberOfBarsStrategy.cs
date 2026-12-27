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

/// <summary>Backward Number of Bars strategy.</summary>
public class BackwardNumberOfBarsStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBarCount;
	private readonly StrategyParam<DateTime> _pAnchorTime;
	private DateTime _anchor;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BackwardNumberOfBarsStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pBarCount = Param(nameof(BarCount), 50).SetDisplay("Bar Count", "Bar Count", "Strategy");
		_pAnchorTime = Param(nameof(AnchorTime), DateTime.MinValue).SetDisplay("Anchor Time", "Anchor Time", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Bar Count.</summary>
	public int BarCount
	{
		get => _pBarCount.Value;
		set => _pBarCount.Value = value;
	}

	/// <summary>Anchor Time.</summary>
	public DateTime AnchorTime
	{
		get => _pAnchorTime.Value;
		set => _pAnchorTime.Value = value;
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
		_anchor = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (BarCount < 1 || AnchorTime != DateTime.MinValue && AnchorTime.Kind != DateTimeKind.Utc)
			throw new InvalidOperationException("A positive bar count and UTC anchor are required.");
		_anchor = AnchorTime == DateTime.MinValue ? time : AnchorTime;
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
		if (!CanTrade)
			return;
		var frame = (TimeSpan)CandleType.Arg;
		var start = _anchor.Subtract(TimeSpan.FromTicks(checked(BarCount * frame.Ticks)));
		var target = candle.OpenTime >= start && candle.OpenTime <= _anchor ? Volume : 0m;
		if (target != Position)
			ApplyTarget(target);
	}

}
