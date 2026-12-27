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

/// <summary>EMA Crossover Short Focus Trailing Stop trading rules.</summary>
public class EmaCrossoverShortFocusTrailingStopStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _shortEmaLength;
	private readonly StrategyParam<int> _midEmaLength;
	private readonly StrategyParam<int> _longEmaLength;
	private readonly StrategyParam<decimal> _trailDistance;
	private readonly StrategyParam<decimal> _trailOffset;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public EmaCrossoverShortFocusTrailingStopStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_shortEmaLength = Param<int>(nameof(ShortEmaLength), 13).SetDisplay(nameof(ShortEmaLength), "ShortEmaLength calculation length.", "Parameters");
		_midEmaLength = Param<int>(nameof(MidEmaLength), 25).SetDisplay(nameof(MidEmaLength), "MidEmaLength calculation length.", "Parameters");
		_longEmaLength = Param<int>(nameof(LongEmaLength), 33).SetDisplay(nameof(LongEmaLength), "LongEmaLength calculation length.", "Parameters");
		_trailDistance = Param<decimal>(nameof(TrailDistance), 10m).SetDisplay(nameof(TrailDistance), "TrailDistance threshold.", "Parameters");
		_trailOffset = Param<decimal>(nameof(TrailOffset), 2m).SetDisplay(nameof(TrailOffset), "TrailOffset threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>ShortEmaLength calculation length.</summary>
	public int ShortEmaLength
	{
		get => _shortEmaLength.Value;
		set => _shortEmaLength.Value = value;
	}

	/// <summary>MidEmaLength calculation length.</summary>
	public int MidEmaLength
	{
		get => _midEmaLength.Value;
		set => _midEmaLength.Value = value;
	}

	/// <summary>LongEmaLength calculation length.</summary>
	public int LongEmaLength
	{
		get => _longEmaLength.Value;
		set => _longEmaLength.Value = value;
	}

	/// <summary>TrailDistance threshold.</summary>
	public decimal TrailDistance
	{
		get => _trailDistance.Value;
		set => _trailDistance.Value = value;
	}

	/// <summary>TrailOffset threshold.</summary>
	public decimal TrailOffset
	{
		get => _trailOffset.Value;
		set => _trailOffset.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;

		_priceArea = null;
		_indicators.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || ShortEmaLength < 1 || MidEmaLength < 1 || LongEmaLength < 1 || TrailDistance <= 0m || TrailOffset < 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = _priceArea = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var fast = Ema("fast", ShortEmaLength, candle.ClosePrice, candle.OpenTime); var middle = Ema("middle", MidEmaLength, candle.ClosePrice, candle.OpenTime); var slow = Ema("slow", LongEmaLength, candle.ClosePrice, candle.OpenTime);
		if (fast is null || middle is null || slow is null || !CanTrade()) return;
		Risk(candle.ClosePrice, 0m, 0m, 0m);
		var step = Security.PriceStep ?? 0.01m;
		var trailing = Position != 0m && (_bestPrice - _entryPrice) * Math.Sign(Position) >= TrailOffset * step && (_bestPrice - candle.ClosePrice) * Math.Sign(Position) >= TrailDistance * step;
		if (Position > 0m && (fast < slow || trailing) || Position < 0m && (fast > middle || trailing)) MoveTo(0m);
		else if (fast >= slow && Position <= 0m) MoveTo(Volume);
		else if (fast < slow && Position >= 0m) MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>() : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private IChartArea _priceArea;
	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (_indicators.TryGetValue(key, out var indicator))
			return indicator;

		indicator = create();
		_indicators.Add(key, indicator);
		if (_priceArea is { } area && key is "fast" or "middle" or "slow")
		{
			var line = DrawIndicator(area, indicator);
			indicator.Changed += (_, value) =>
			{
				var data = area.Chart.CreateData();
				data.Group(value.Time).Add(line, value);
				area.Chart.Draw(data);
			};
		}
		return indicator;
	}

	private decimal _entryPrice;
	private decimal _filledPosition;
	private decimal _bestPrice;

	private void TrackFill(Subscription subscription, MyTrade trade)
	{
		var current = Position;
		if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition)) _entryPrice = trade.Trade.Price;
		else if (Math.Abs(current) > Math.Abs(_filledPosition)) _entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
		if (current != 0m && (Math.Sign(current) != Math.Sign(_filledPosition) || Math.Abs(current) > Math.Abs(_filledPosition))) _bestPrice = _entryPrice;
		_filledPosition = current;
	}

	private bool Risk(decimal price, decimal stopDistance, decimal profitDistance, decimal trailingDistance)
	{
		if (Position == 0m) return false;
		var direction = Math.Sign(Position);
		_bestPrice = direction > 0 ? Math.Max(_bestPrice, price) : Math.Min(_bestPrice, price);
		return stopDistance > 0m && (price - _entryPrice) * direction <= -stopDistance
			|| profitDistance > 0m && (price - _entryPrice) * direction >= profitDistance
			|| trailingDistance > 0m && (_bestPrice - price) * direction >= trailingDistance;
	}

}
