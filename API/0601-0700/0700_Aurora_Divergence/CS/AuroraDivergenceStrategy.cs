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

/// <summary>Aurora Divergence trading rules.</summary>
public class AuroraDivergenceStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _lookback;
	private readonly StrategyParam<int> _zLength;
	private readonly StrategyParam<decimal> _zThreshold;
	private readonly StrategyParam<bool> _useZFilter;
	private readonly StrategyParam<DataType> _htfCandleType;
	private readonly StrategyParam<int> _htfMaLength;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<decimal> _atrThreshold;
	private readonly StrategyParam<decimal> _stopAtrMultiplier;
	private readonly StrategyParam<decimal> _profitAtrMultiplier;
	private readonly StrategyParam<int> _maxBarsInTrade;
	private readonly StrategyParam<int> _cooldownBars;
	private readonly StrategyParam<bool> _isHtfFilterEnabled;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousClose;
	private decimal _obv;
	private int _barsHeld;
	private int _cooldown;
	private decimal _timePosition;

	/// <summary>Initializes the strategy parameters.</summary>
	public AuroraDivergenceStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_lookback = Param<int>(nameof(Lookback), 20).SetDisplay(nameof(Lookback), "Lookback calculation length.", "Parameters");
		_zLength = Param<int>(nameof(ZLength), 20).SetDisplay(nameof(ZLength), "ZLength calculation length.", "Parameters");
		_zThreshold = Param<decimal>(nameof(ZThreshold), 1m).SetDisplay(nameof(ZThreshold), "ZThreshold threshold.", "Parameters");
		_useZFilter = Param<bool>("UseZFilter", false).SetDisplay("UseZFilter", "UseZFilter switch.", "Parameters");
		_htfCandleType = Param<DataType>(nameof(HtfCandleType), TimeSpan.FromHours(1).TimeFrame()).SetDisplay(nameof(HtfCandleType), "Completed higher timeframe trend candles.", "Parameters");
		_htfMaLength = Param<int>(nameof(HtfMaLength), 20).SetDisplay(nameof(HtfMaLength), "HtfMaLength calculation length.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 14).SetDisplay(nameof(AtrLength), "AtrLength calculation length.", "Parameters");
		_atrThreshold = Param<decimal>(nameof(AtrThreshold), 0m).SetDisplay(nameof(AtrThreshold), "AtrThreshold threshold.", "Parameters");
		_stopAtrMultiplier = Param<decimal>(nameof(StopAtrMultiplier), 2m).SetDisplay(nameof(StopAtrMultiplier), "StopAtrMultiplier threshold.", "Parameters");
		_profitAtrMultiplier = Param<decimal>(nameof(ProfitAtrMultiplier), 3m).SetDisplay(nameof(ProfitAtrMultiplier), "ProfitAtrMultiplier threshold.", "Parameters");
		_maxBarsInTrade = Param<int>(nameof(MaxBarsInTrade), 50).SetDisplay(nameof(MaxBarsInTrade), "MaxBarsInTrade calculation length.", "Parameters");
		_cooldownBars = Param<int>(nameof(CooldownBars), 5).SetDisplay(nameof(CooldownBars), "CooldownBars calculation length.", "Parameters");
		_isHtfFilterEnabled = Param(nameof(IsHtfFilterEnabled), true).SetDisplay(nameof(IsHtfFilterEnabled), "Require completed higher timeframe trend confirmation.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, _) => { if (Position == 0m && _timePosition != 0m) { _cooldown = CooldownBars; _barsHeld = 0; } else if (Math.Sign(Position) != Math.Sign(_timePosition)) _barsHeld = 0; _timePosition = Position; };
		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Lookback calculation length.</summary>
	public int Lookback
	{
		get => _lookback.Value;
		set => _lookback.Value = value;
	}

	/// <summary>ZLength calculation length.</summary>
	public int ZLength
	{
		get => _zLength.Value;
		set => _zLength.Value = value;
	}

	/// <summary>ZThreshold threshold.</summary>
	public decimal ZThreshold
	{
		get => _zThreshold.Value;
		set => _zThreshold.Value = value;
	}

	/// <summary>UseZFilter switch.</summary>
	public bool IsZFilterUsed
	{
		get => _useZFilter.Value;
		set => _useZFilter.Value = value;
	}

	/// <summary>Completed higher timeframe trend candles.</summary>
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

	/// <summary>AtrLength calculation length.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>AtrThreshold threshold.</summary>
	public decimal AtrThreshold
	{
		get => _atrThreshold.Value;
		set => _atrThreshold.Value = value;
	}

	/// <summary>StopAtrMultiplier threshold.</summary>
	public decimal StopAtrMultiplier
	{
		get => _stopAtrMultiplier.Value;
		set => _stopAtrMultiplier.Value = value;
	}

	/// <summary>ProfitAtrMultiplier threshold.</summary>
	public decimal ProfitAtrMultiplier
	{
		get => _profitAtrMultiplier.Value;
		set => _profitAtrMultiplier.Value = value;
	}

	/// <summary>MaxBarsInTrade calculation length.</summary>
	public int MaxBarsInTrade
	{
		get => _maxBarsInTrade.Value;
		set => _maxBarsInTrade.Value = value;
	}

	/// <summary>CooldownBars calculation length.</summary>
	public int CooldownBars
	{
		get => _cooldownBars.Value;
		set => _cooldownBars.Value = value;
	}

	/// <summary>Whether entries require completed higher timeframe trend confirmation.</summary>
	public bool IsHtfFilterEnabled
	{
		get => _isHtfFilterEnabled.Value;
		set => _isHtfFilterEnabled.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousClose = null; _obv = _timePosition = 0m; _barsHeld = _cooldown = 0;
		_indicators.Clear();
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
		_higherBuckets.Clear(); _higherValues.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || Lookback < 2 || ZLength < 2 || ZThreshold < 0m || IsHtfFilterEnabled && !IsFrameValid(HtfCandleType) || HtfMaLength < 1 || AtrLength < 1 || AtrThreshold < 0m || StopAtrMultiplier <= 0m || ProfitAtrMultiplier <= 0m || MaxBarsInTrade < 1 || CooldownBars < 0)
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
		if (_previousClose is decimal old) _obv += Math.Sign(candle.ClosePrice - old) * candle.TotalVolume; _previousClose = candle.ClosePrice;
		var prices = Window("price", candle.ClosePrice, Lookback); var volumes = Window("obv", _obv, Lookback); var z = Window("z", candle.ClosePrice, ZLength);
		var trend = IsHtfFilterEnabled ? Higher("trend", (TimeSpan)HtfCandleType.Arg, HtfMaLength, candle, false) : null; var atr = Atr("atr", AtrLength, candle);
		if (Position != 0m) _barsHeld++; else if (_cooldown > 0) _cooldown--;
		if (!CanTrade()) return;
		if (Position != 0m && (atr is > 0m && Risk(candle.ClosePrice, atr.Value * StopAtrMultiplier, atr.Value * ProfitAtrMultiplier, 0m) || _barsHeld >= MaxBarsInTrade)) { MoveTo(0m); return; }
		if (prices.Count < Lookback || z.Count < ZLength || IsHtfFilterEnabled && trend is null || atr is null || atr <= AtrThreshold || _cooldown > 0) return;
		var priceSlope = Slope(prices); var obvSlope = Slope(volumes); var sd = Sd(z); var score = sd == 0m ? 0m : (candle.ClosePrice - z.Average()) / sd;
		if (priceSlope < 0m && obvSlope > 0m && (!IsHtfFilterEnabled || candle.ClosePrice > trend) && (!IsZFilterUsed || score <= -ZThreshold) && Position <= 0m) MoveTo(Volume);
		else if (priceSlope > 0m && obvSlope < 0m && (!IsHtfFilterEnabled || candle.ClosePrice < trend) && (!IsZFilterUsed || score >= ZThreshold) && Position >= 0m) MoveTo(-Volume);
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

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

	private static decimal Sd(IReadOnlyList<decimal> values)
	{
		var mean = values.Average();
		return (decimal)Math.Sqrt((double)(values.Sum(v => (v - mean) * (v - mean)) / values.Count));
	}

	private static decimal Slope(IReadOnlyList<decimal> values)
	{
		var n = values.Count; var center = (n - 1m) / 2m; var mean = values.Average();
		var numerator = values.Select((v, i) => (i - center) * (v - mean)).Sum();
		return numerator / (n * (n * n - 1m) / 12m);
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

	private decimal? Mean(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Average();
	}

}
