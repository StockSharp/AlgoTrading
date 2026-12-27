namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Charting;
using System.Drawing;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>EMA Crossover Take Profit trading rules.</summary>
public class EMACrossoverTakeProfitStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _fastEmaLength;
	private readonly StrategyParam<int> _slowEmaLength;
	private readonly StrategyParam<int> _referenceEmaLength;
	private readonly StrategyParam<decimal> _targetMultiplier1;
	private readonly StrategyParam<decimal> _targetMultiplier2;
	private readonly StrategyParam<decimal> _targetMultiplier3;
	private readonly StrategyParam<decimal> _targetMultiplier4;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private IChartCandleElement _candleElement;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousDifference;
	private decimal _signalRange;
	/// <summary>Latest reference EMA, independent of the entry signal.</summary>
	public decimal? ReferenceEma { get; private set; }
	/// <summary>Four frozen entry targets, expressed as prices.</summary>
	public decimal[] TargetPrices => Position == 0m ? [] : new[] { TargetMultiplier1, TargetMultiplier2, TargetMultiplier3, TargetMultiplier4 }.Select(m => _entryPrice + Math.Sign(Position) * _signalRange * m).ToArray();
	/// <summary>Positive for bullish candle colouring; negative for bearish.</summary>
	public int CandleDirection { get; private set; }

	/// <summary>Initializes the strategy parameters.</summary>
	public EMACrossoverTakeProfitStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_fastEmaLength = Param<int>(nameof(FastEmaLength), 20).SetDisplay(nameof(FastEmaLength), "FastEmaLength calculation length.", "Parameters");
		_slowEmaLength = Param<int>(nameof(SlowEmaLength), 50).SetDisplay(nameof(SlowEmaLength), "SlowEmaLength calculation length.", "Parameters");
		_referenceEmaLength = Param<int>(nameof(ReferenceEmaLength), 200).SetDisplay(nameof(ReferenceEmaLength), "ReferenceEmaLength calculation length.", "Parameters");
		_targetMultiplier1 = Param<decimal>(nameof(TargetMultiplier1), 1m).SetDisplay(nameof(TargetMultiplier1), "TargetMultiplier1 threshold.", "Parameters");
		_targetMultiplier2 = Param<decimal>(nameof(TargetMultiplier2), 2m).SetDisplay(nameof(TargetMultiplier2), "TargetMultiplier2 threshold.", "Parameters");
		_targetMultiplier3 = Param<decimal>(nameof(TargetMultiplier3), 3m).SetDisplay(nameof(TargetMultiplier3), "TargetMultiplier3 threshold.", "Parameters");
		_targetMultiplier4 = Param<decimal>(nameof(TargetMultiplier4), 4m).SetDisplay(nameof(TargetMultiplier4), "TargetMultiplier4 threshold.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 3m).SetDisplay(nameof(StopLossPercent), "StopLossPercent threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>FastEmaLength calculation length.</summary>
	public int FastEmaLength
	{
		get => _fastEmaLength.Value;
		set => _fastEmaLength.Value = value;
	}

	/// <summary>SlowEmaLength calculation length.</summary>
	public int SlowEmaLength
	{
		get => _slowEmaLength.Value;
		set => _slowEmaLength.Value = value;
	}

	/// <summary>ReferenceEmaLength calculation length.</summary>
	public int ReferenceEmaLength
	{
		get => _referenceEmaLength.Value;
		set => _referenceEmaLength.Value = value;
	}

	/// <summary>TargetMultiplier1 threshold.</summary>
	public decimal TargetMultiplier1
	{
		get => _targetMultiplier1.Value;
		set => _targetMultiplier1.Value = value;
	}

	/// <summary>TargetMultiplier2 threshold.</summary>
	public decimal TargetMultiplier2
	{
		get => _targetMultiplier2.Value;
		set => _targetMultiplier2.Value = value;
	}

	/// <summary>TargetMultiplier3 threshold.</summary>
	public decimal TargetMultiplier3
	{
		get => _targetMultiplier3.Value;
		set => _targetMultiplier3.Value = value;
	}

	/// <summary>TargetMultiplier4 threshold.</summary>
	public decimal TargetMultiplier4
	{
		get => _targetMultiplier4.Value;
		set => _targetMultiplier4.Value = value;
	}

	/// <summary>StopLossPercent threshold.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_candleElement = null;
		_lastTime = default;
		_pending = null;
		_previousDifference = ReferenceEma = null; _signalRange = 0m; CandleDirection = 0;
		_priceArea = null;
		_indicators.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaLength < 1 || SlowEmaLength < 1 || ReferenceEmaLength < 1 || TargetMultiplier1 <= 0m || TargetMultiplier2 <= TargetMultiplier1 || TargetMultiplier3 <= TargetMultiplier2 || TargetMultiplier4 <= TargetMultiplier3 || StopLossPercent <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = _priceArea = CreateChartArea();
		if (area is not null)
		{
			_candleElement = DrawCandles(area, candles);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var fast = Ema("fast", FastEmaLength, candle.ClosePrice, candle.OpenTime); var slow = Ema("slow", SlowEmaLength, candle.ClosePrice, candle.OpenTime); ReferenceEma = Ema("reference", ReferenceEmaLength, candle.ClosePrice, candle.OpenTime);
		if (fast is null || slow is null) return;
		CandleDirection = Math.Sign(fast.Value - slow.Value);
		if (_candleElement is not null)
		{
			var chart = GetChart(); var data = chart.CreateData(); data.Group(candle.OpenTime).Add(_candleElement, CandleDirection >= 0 ? Color.Green : Color.Red); chart.Draw(data);
		}
		var before = _previousDifference; _previousDifference = fast - slow;
		if (!CanTrade()) return;
		if (Position != 0m && (Risk(candle.ClosePrice, _entryPrice * StopLossPercent / 100m, 0m, 0m) || TargetPrices.Any(target => (candle.ClosePrice - target) * Math.Sign(Position) >= 0m))) { MoveTo(0m); return; }
		if (candle.HighPrice <= candle.LowPrice) return;
		if (before <= 0m && fast > slow && Position <= 0m) { _signalRange = candle.HighPrice - candle.LowPrice; MoveTo(Volume); }
		else if (before >= 0m && fast < slow && Position >= 0m) { _signalRange = candle.HighPrice - candle.LowPrice; MoveTo(-Volume); }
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
		if (_priceArea is { } area && key is "fast" or "slow" or "reference")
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
