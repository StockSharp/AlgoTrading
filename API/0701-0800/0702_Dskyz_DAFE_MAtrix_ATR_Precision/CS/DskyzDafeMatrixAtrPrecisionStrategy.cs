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

/// <summary>Dskyz DAFE MAtrix ATR Precision trading rules.</summary>
public class DskyzDafeMatrixAtrPrecisionStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<string> _fastMaType;
	private readonly StrategyParam<int> _fastMaLength;
	private readonly StrategyParam<string> _slowMaType;
	private readonly StrategyParam<int> _slowMaLength;
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<decimal> _atrMultiplier;
	private readonly StrategyParam<bool> _useTrendFilter;
	private readonly StrategyParam<int> _trendMaLength;
	private readonly StrategyParam<decimal> _minimumVolume;
	private readonly StrategyParam<decimal> _volatilityThreshold;
	private readonly StrategyParam<int> _tradingStartHour;
	private readonly StrategyParam<int> _tradingEndHour;
	private readonly StrategyParam<decimal> _trailingStopAtrMultiplier;
	private readonly StrategyParam<decimal> _profitTargetAtrMultiplier;
	private readonly StrategyParam<decimal> _fixedStopAtrMultiplier;
	private readonly StrategyParam<decimal> _tradeQuantity;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public DskyzDafeMatrixAtrPrecisionStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_fastMaType = Param<string>(nameof(FastMaType), "EMA").SetDisplay(nameof(FastMaType), "FastMaType selection.", "Parameters");
		_fastMaLength = Param<int>(nameof(FastMaLength), 9).SetDisplay(nameof(FastMaLength), "FastMaLength calculation length.", "Parameters");
		_slowMaType = Param<string>(nameof(SlowMaType), "SMA").SetDisplay(nameof(SlowMaType), "SlowMaType selection.", "Parameters");
		_slowMaLength = Param<int>(nameof(SlowMaLength), 30).SetDisplay(nameof(SlowMaLength), "SlowMaLength calculation length.", "Parameters");
		_atrPeriod = Param<int>(nameof(AtrPeriod), 14).SetDisplay(nameof(AtrPeriod), "AtrPeriod calculation length.", "Parameters");
		_atrMultiplier = Param<decimal>(nameof(AtrMultiplier), 1m).SetDisplay(nameof(AtrMultiplier), "AtrMultiplier threshold.", "Parameters");
		_useTrendFilter = Param<bool>("UseTrendFilter", true).SetDisplay("UseTrendFilter", "UseTrendFilter switch.", "Parameters");
		_trendMaLength = Param<int>(nameof(TrendMaLength), 100).SetDisplay(nameof(TrendMaLength), "TrendMaLength calculation length.", "Parameters");
		_minimumVolume = Param<decimal>(nameof(MinimumVolume), 0m).SetDisplay(nameof(MinimumVolume), "MinimumVolume threshold.", "Parameters");
		_volatilityThreshold = Param<decimal>(nameof(VolatilityThreshold), 0m).SetDisplay(nameof(VolatilityThreshold), "VolatilityThreshold threshold.", "Parameters");
		_tradingStartHour = Param<int>(nameof(TradingStartHour), 0).SetDisplay(nameof(TradingStartHour), "TradingStartHour calculation length.", "Parameters");
		_tradingEndHour = Param<int>(nameof(TradingEndHour), 24).SetDisplay(nameof(TradingEndHour), "TradingEndHour calculation length.", "Parameters");
		_trailingStopAtrMultiplier = Param<decimal>(nameof(TrailingStopAtrMultiplier), 2m).SetDisplay(nameof(TrailingStopAtrMultiplier), "TrailingStopAtrMultiplier threshold.", "Parameters");
		_profitTargetAtrMultiplier = Param<decimal>(nameof(ProfitTargetAtrMultiplier), 3m).SetDisplay(nameof(ProfitTargetAtrMultiplier), "ProfitTargetAtrMultiplier threshold.", "Parameters");
		_fixedStopAtrMultiplier = Param<decimal>(nameof(FixedStopAtrMultiplier), 2m).SetDisplay(nameof(FixedStopAtrMultiplier), "FixedStopAtrMultiplier threshold.", "Parameters");
		_tradeQuantity = Param<decimal>(nameof(TradeQuantity), 1m).SetDisplay(nameof(TradeQuantity), "TradeQuantity threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>FastMaType selection.</summary>
	public string FastMaType
	{
		get => _fastMaType.Value;
		set => _fastMaType.Value = value;
	}

	/// <summary>FastMaLength calculation length.</summary>
	public int FastMaLength
	{
		get => _fastMaLength.Value;
		set => _fastMaLength.Value = value;
	}

	/// <summary>SlowMaType selection.</summary>
	public string SlowMaType
	{
		get => _slowMaType.Value;
		set => _slowMaType.Value = value;
	}

	/// <summary>SlowMaLength calculation length.</summary>
	public int SlowMaLength
	{
		get => _slowMaLength.Value;
		set => _slowMaLength.Value = value;
	}

	/// <summary>AtrPeriod calculation length.</summary>
	public int AtrPeriod
	{
		get => _atrPeriod.Value;
		set => _atrPeriod.Value = value;
	}

	/// <summary>AtrMultiplier threshold.</summary>
	public decimal AtrMultiplier
	{
		get => _atrMultiplier.Value;
		set => _atrMultiplier.Value = value;
	}

	/// <summary>UseTrendFilter switch.</summary>
	public bool IsTrendFilterUsed
	{
		get => _useTrendFilter.Value;
		set => _useTrendFilter.Value = value;
	}

	/// <summary>TrendMaLength calculation length.</summary>
	public int TrendMaLength
	{
		get => _trendMaLength.Value;
		set => _trendMaLength.Value = value;
	}

	/// <summary>MinimumVolume threshold.</summary>
	public decimal MinimumVolume
	{
		get => _minimumVolume.Value;
		set => _minimumVolume.Value = value;
	}

	/// <summary>VolatilityThreshold threshold.</summary>
	public decimal VolatilityThreshold
	{
		get => _volatilityThreshold.Value;
		set => _volatilityThreshold.Value = value;
	}

	/// <summary>TradingStartHour calculation length.</summary>
	public int TradingStartHour
	{
		get => _tradingStartHour.Value;
		set => _tradingStartHour.Value = value;
	}

	/// <summary>TradingEndHour calculation length.</summary>
	public int TradingEndHour
	{
		get => _tradingEndHour.Value;
		set => _tradingEndHour.Value = value;
	}

	/// <summary>TrailingStopAtrMultiplier threshold.</summary>
	public decimal TrailingStopAtrMultiplier
	{
		get => _trailingStopAtrMultiplier.Value;
		set => _trailingStopAtrMultiplier.Value = value;
	}

	/// <summary>ProfitTargetAtrMultiplier threshold.</summary>
	public decimal ProfitTargetAtrMultiplier
	{
		get => _profitTargetAtrMultiplier.Value;
		set => _profitTargetAtrMultiplier.Value = value;
	}

	/// <summary>FixedStopAtrMultiplier threshold.</summary>
	public decimal FixedStopAtrMultiplier
	{
		get => _fixedStopAtrMultiplier.Value;
		set => _fixedStopAtrMultiplier.Value = value;
	}

	/// <summary>TradeQuantity threshold.</summary>
	public decimal TradeQuantity
	{
		get => _tradeQuantity.Value;
		set => _tradeQuantity.Value = value;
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
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastMaType is not ("EMA" or "SMA" or "WMA") || SlowMaType is not ("EMA" or "SMA" or "WMA") || FastMaLength < 1 || SlowMaLength < 1 || AtrPeriod < 1 || AtrMultiplier <= 0m || TrendMaLength < 1 || MinimumVolume < 0m || VolatilityThreshold < 0m || TradingStartHour < 0 || TradingStartHour > 23 || TradingEndHour < 0 || TradingEndHour > 24 || TradingStartHour == TradingEndHour || TrailingStopAtrMultiplier < 0m || ProfitTargetAtrMultiplier <= 0m || FixedStopAtrMultiplier <= 0m || TradeQuantity <= 0m)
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
		var fast = Ma("fast", FastMaType, FastMaLength, candle); var slow = Ma("slow", SlowMaType, SlowMaLength, candle); var trend = Ema("trend", TrendMaLength, candle.ClosePrice, candle.OpenTime); var atr = Atr("atr", AtrPeriod, candle);
		if (fast is null || slow is null || atr is not > 0m || IsTrendFilterUsed && trend is null || !CanTrade()) return;
		if (Risk(candle.ClosePrice, atr.Value * FixedStopAtrMultiplier, atr.Value * ProfitTargetAtrMultiplier, atr.Value * TrailingStopAtrMultiplier)) { MoveTo(0m); return; }
		if (candle.TotalVolume < MinimumVolume || atr * AtrMultiplier < VolatilityThreshold || !InSession(candle.OpenTime, TradingStartHour, TradingEndHour)) return;
		if (fast > slow && (!IsTrendFilterUsed || candle.ClosePrice > trend) && Position <= 0m) MoveTo(TradeQuantity);
		else if (fast < slow && (!IsTrendFilterUsed || candle.ClosePrice < trend) && Position >= 0m) MoveTo(-TradeQuantity);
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
	private decimal? Ma(string key, string type, int length, ICandleMessage candle) => type == "EMA" ? Ema(key, length, candle.ClosePrice, candle.OpenTime) : type == "WMA" ? Wma(key, length, candle.ClosePrice) : Mean(key, length, candle.ClosePrice);
	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private IChartArea _priceArea;
	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (_indicators.TryGetValue(key, out var indicator))
			return indicator;

		indicator = create();
		_indicators.Add(key, indicator);
		if (_priceArea is { } area && key is "trend")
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

	private decimal? Atr(string key, int length, ICandleMessage candle) => ReadCandle(Indicator(key, () => new AverageTrueRange { Length = length }), candle);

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

	private decimal? Wma(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Select((v, i) => v * (i + 1)).Sum() / (length * (length + 1m) / 2m);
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

	private static bool InSession(DateTime time, int start, int end) => start < end ? time.Hour >= start && time.Hour < end : time.Hour >= start || time.Hour < end;
}
