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

/// <summary>Dual Selector V2 Cryptogyani trading rules.</summary>
public class DualSelectorV2CryptogyaniStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _strategySelector;
	private readonly StrategyParam<int> _fastLength;
	private readonly StrategyParam<int> _slowLength;
	private readonly StrategyParam<DataType> _htfCandleType;
	private readonly StrategyParam<int> _htfMaLength;
	private readonly StrategyParam<bool> _isTrailingProfitEnabled;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private readonly StrategyParam<decimal> _trailingProfitPercent;
	private readonly StrategyParam<decimal> _partialProfitPercent;
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<decimal> _stopAtrMultiplier;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousDifference;
	private bool _partialTaken;
	private decimal _partialPosition;

	/// <summary>Initializes the strategy parameters.</summary>
	public DualSelectorV2CryptogyaniStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_strategySelector = Param<int>(nameof(StrategySelector), 1).SetDisplay(nameof(StrategySelector), "StrategySelector calculation length.", "Parameters");
		_fastLength = Param<int>(nameof(FastLength), 10).SetDisplay(nameof(FastLength), "FastLength calculation length.", "Parameters");
		_slowLength = Param<int>(nameof(SlowLength), 30).SetDisplay(nameof(SlowLength), "SlowLength calculation length.", "Parameters");
		_htfCandleType = Param<DataType>(nameof(HtfCandleType), TimeSpan.FromHours(1).TimeFrame()).SetDisplay(nameof(HtfCandleType), "Completed higher timeframe candles.", "Parameters");
		_htfMaLength = Param<int>(nameof(HtfMaLength), 20).SetDisplay(nameof(HtfMaLength), "HtfMaLength calculation length.", "Parameters");
		_isTrailingProfitEnabled = Param<bool>(nameof(IsTrailingProfitEnabled), false).SetDisplay(nameof(IsTrailingProfitEnabled), "IsTrailingProfitEnabled switch.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 2m).SetDisplay(nameof(TakeProfitPercent), "TakeProfitPercent threshold.", "Parameters");
		_trailingProfitPercent = Param<decimal>(nameof(TrailingProfitPercent), 1m).SetDisplay(nameof(TrailingProfitPercent), "TrailingProfitPercent threshold.", "Parameters");
		_partialProfitPercent = Param<decimal>(nameof(PartialProfitPercent), 50m).SetDisplay(nameof(PartialProfitPercent), "PartialProfitPercent threshold.", "Parameters");
		_atrPeriod = Param<int>(nameof(AtrPeriod), 14).SetDisplay(nameof(AtrPeriod), "AtrPeriod calculation length.", "Parameters");
		_stopAtrMultiplier = Param<decimal>(nameof(StopAtrMultiplier), 2m).SetDisplay(nameof(StopAtrMultiplier), "StopAtrMultiplier threshold.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, _) => { if (Position == 0m) _partialTaken = false; else if (Position < _partialPosition) _partialTaken = true; _partialPosition = Position; };
		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>StrategySelector calculation length.</summary>
	public int StrategySelector
	{
		get => _strategySelector.Value;
		set => _strategySelector.Value = value;
	}

	/// <summary>FastLength calculation length.</summary>
	public int FastLength
	{
		get => _fastLength.Value;
		set => _fastLength.Value = value;
	}

	/// <summary>SlowLength calculation length.</summary>
	public int SlowLength
	{
		get => _slowLength.Value;
		set => _slowLength.Value = value;
	}

	/// <summary>Completed higher timeframe candles.</summary>
	public DataType HtfCandleType
	{
		get => _htfCandleType.Value;
		set => _htfCandleType.Value = value;
	}

	/// <summary>HtfMaLength calculation length.</summary>
	public int HtfMaLength
	{
		get => _htfMaLength.Value;
		set => _htfMaLength.Value = value;
	}

	/// <summary>IsTrailingProfitEnabled switch.</summary>
	public bool IsTrailingProfitEnabled
	{
		get => _isTrailingProfitEnabled.Value;
		set => _isTrailingProfitEnabled.Value = value;
	}

	/// <summary>TakeProfitPercent threshold.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
	}

	/// <summary>TrailingProfitPercent threshold.</summary>
	public decimal TrailingProfitPercent
	{
		get => _trailingProfitPercent.Value;
		set => _trailingProfitPercent.Value = value;
	}

	/// <summary>PartialProfitPercent threshold.</summary>
	public decimal PartialProfitPercent
	{
		get => _partialProfitPercent.Value;
		set => _partialProfitPercent.Value = value;
	}

	/// <summary>AtrPeriod calculation length.</summary>
	public int AtrPeriod
	{
		get => _atrPeriod.Value;
		set => _atrPeriod.Value = value;
	}

	/// <summary>StopAtrMultiplier threshold.</summary>
	public decimal StopAtrMultiplier
	{
		get => _stopAtrMultiplier.Value;
		set => _stopAtrMultiplier.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousDifference = null; _partialTaken = false; _partialPosition = 0m;
		_indicators.Clear();
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
		_higherBuckets.Clear(); _higherValues.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || StrategySelector < 1 || StrategySelector > 2 || FastLength < 1 || SlowLength < 1 || !IsFrameValid(HtfCandleType) || HtfMaLength < 1 || TakeProfitPercent <= 0m || TrailingProfitPercent <= 0m || PartialProfitPercent <= 0m || PartialProfitPercent >= 100m || AtrPeriod < 1 || StopAtrMultiplier <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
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
		var fast = Mean("fast", FastLength, candle.ClosePrice); var slow = Mean("slow", SlowLength, candle.ClosePrice); var higher = Higher("trend", (TimeSpan)HtfCandleType.Arg, HtfMaLength, candle, false); var atr = Atr("atr", AtrPeriod, candle);
		if (fast is null || slow is null) return;
		var before = _previousDifference; _previousDifference = fast - slow;
		if (!CanTrade()) return;
		if (Position > 0m)
		{
			Risk(candle.ClosePrice, 0m, 0m, 0m);
			if (StrategySelector == 1)
			{
				var reached = candle.ClosePrice >= _entryPrice * (1m + TakeProfitPercent / 100m);
				if (!IsTrailingProfitEnabled && reached || IsTrailingProfitEnabled && _bestPrice >= _entryPrice * (1m + TakeProfitPercent / 100m) && candle.ClosePrice <= _bestPrice * (1m - TrailingProfitPercent / 100m)) MoveTo(0m);
			}
			else if (atr is > 0m && Risk(candle.ClosePrice, atr.Value * StopAtrMultiplier, 0m, 0m)) MoveTo(0m);
			else if (!_partialTaken && candle.ClosePrice >= _entryPrice * (1m + TakeProfitPercent / 100m))
			{
				var step = Security.VolumeStep ?? 0.001m; var remaining = Math.Floor(Position * (1m - PartialProfitPercent / 100m) / step) * step;
				if (remaining >= (Security.MinVolume ?? step) && remaining < Position) MoveTo(remaining);
			}
			return;
		}
		if (before <= 0m && fast > slow && (StrategySelector == 1 || higher is decimal trend && candle.ClosePrice > trend)) MoveTo(Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>(null) : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private decimal? Atr(string key, int length, ICandleMessage candle) => ReadCandle(Indicator(key, () => new AverageTrueRange { Length = length }), candle);

	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (!_indicators.TryGetValue(key, out var indicator)) _indicators.Add(key, indicator = create());
		return indicator;
	}

	private static decimal? ReadCandle(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(new CandleIndicatorValue(indicator, candle));
		return indicator.IsFormed && !value.IsEmpty ? value.GetValue<decimal>() : null;
	}

	private decimal? Mean(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Average();
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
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

	private readonly Dictionary<string, (DateTime bucket, int count)> _higherBuckets = new();
	private readonly Dictionary<string, decimal?> _higherValues = new();

	private decimal? Higher(string key, TimeSpan frame, int length, ICandleMessage candle, bool isEma)
	{
		var basis = (TimeSpan)CandleType.Arg; var bucket = new DateTime(candle.OpenTime.Ticks / frame.Ticks * frame.Ticks, DateTimeKind.Utc);
		var count = _higherBuckets.TryGetValue(key, out var old) && old.bucket == bucket ? old.count + 1 : candle.OpenTime == bucket ? 1 : 0;
		_higherBuckets[key] = (bucket, count);
		if (candle.OpenTime + basis == bucket + frame && count == frame.Ticks / basis.Ticks)
			_higherValues[key] = isEma ? Ema("higher:" + key, length, candle.ClosePrice, candle.OpenTime) : Mean("higher:" + key, length, candle.ClosePrice);
		return _higherValues.TryGetValue(key, out var value) ? value : null;
	}

	private bool IsFrameValid(DataType type) => type?.Arg is TimeSpan frame && CandleType.Arg is TimeSpan basis && frame >= basis && frame.Ticks % basis.Ticks == 0;

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

}
