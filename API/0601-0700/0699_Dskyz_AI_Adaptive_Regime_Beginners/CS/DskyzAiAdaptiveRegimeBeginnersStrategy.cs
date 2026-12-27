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

/// <summary>Dskyz AI Adaptive Regime Beginners trading rules.</summary>
public class DskyzAiAdaptiveRegimeBeginnersStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _fastEmaLength;
	private readonly StrategyParam<int> _slowEmaLength;
	private readonly StrategyParam<int> _adxPeriod;
	private readonly StrategyParam<decimal> _adxThreshold;
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<decimal> _stopAtrMultiplier;
	private readonly StrategyParam<decimal> _profitAtrMultiplier;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public DskyzAiAdaptiveRegimeBeginnersStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_fastEmaLength = Param<int>(nameof(FastEmaLength), 9).SetDisplay(nameof(FastEmaLength), "FastEmaLength calculation length.", "Parameters");
		_slowEmaLength = Param<int>(nameof(SlowEmaLength), 21).SetDisplay(nameof(SlowEmaLength), "SlowEmaLength calculation length.", "Parameters");
		_adxPeriod = Param<int>(nameof(AdxPeriod), 14).SetDisplay(nameof(AdxPeriod), "AdxPeriod calculation length.", "Parameters");
		_adxThreshold = Param<decimal>(nameof(AdxThreshold), 20m).SetDisplay(nameof(AdxThreshold), "AdxThreshold threshold.", "Parameters");
		_atrPeriod = Param<int>(nameof(AtrPeriod), 14).SetDisplay(nameof(AtrPeriod), "AtrPeriod calculation length.", "Parameters");
		_stopAtrMultiplier = Param<decimal>(nameof(StopAtrMultiplier), 2m).SetDisplay(nameof(StopAtrMultiplier), "StopAtrMultiplier threshold.", "Parameters");
		_profitAtrMultiplier = Param<decimal>(nameof(ProfitAtrMultiplier), 3m).SetDisplay(nameof(ProfitAtrMultiplier), "ProfitAtrMultiplier threshold.", "Parameters");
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

	/// <summary>AdxPeriod calculation length.</summary>
	public int AdxPeriod
	{
		get => _adxPeriod.Value;
		set => _adxPeriod.Value = value;
	}

	/// <summary>AdxThreshold threshold.</summary>
	public decimal AdxThreshold
	{
		get => _adxThreshold.Value;
		set => _adxThreshold.Value = value;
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

	/// <summary>ProfitAtrMultiplier threshold.</summary>
	public decimal ProfitAtrMultiplier
	{
		get => _profitAtrMultiplier.Value;
		set => _profitAtrMultiplier.Value = value;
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
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaLength < 1 || SlowEmaLength < 1 || AdxPeriod < 1 || AdxThreshold < 0m || AdxThreshold > 100m || AtrPeriod < 1 || StopAtrMultiplier <= 0m || ProfitAtrMultiplier <= 0m)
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
		var fast = Ema("fast", FastEmaLength, candle.ClosePrice, candle.OpenTime); var slow = Ema("slow", SlowEmaLength, candle.ClosePrice, candle.OpenTime); var adx = Adx(AdxPeriod, candle); var atr = Atr("atr", AtrPeriod, candle);
		if (fast is null || slow is null || adx is null || atr is not > 0m || !CanTrade()) return;
		if (Risk(candle.ClosePrice, atr.Value * StopAtrMultiplier, atr.Value * ProfitAtrMultiplier, 0m)) MoveTo(0m);
		else if (adx >= AdxThreshold && fast > slow && Position <= 0m) MoveTo(Volume);
		else if (adx >= AdxThreshold && fast < slow && Position >= 0m) MoveTo(-Volume);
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
		if (_priceArea is { } area && key is "fast" or "slow")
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

	private decimal? Adx(int length, ICandleMessage candle)
	{
		var plus = Di(true, length, candle); var minus = Di(false, length, candle);
		if (plus is null || minus is null) return null;
		return Read(Indicator("adx", () => new SmoothedMovingAverage { Length = length }), plus + minus == 0m ? 0m : 100m * Math.Abs(plus.Value - minus.Value) / (plus.Value + minus.Value), candle.OpenTime);
	}

	private decimal? Di(bool plus, int length, ICandleMessage candle) => ReadCandle(Indicator(plus ? "di+" : "di-", () => plus ? new DiPlus { Length = length } : new DiMinus { Length = length }), candle);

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
