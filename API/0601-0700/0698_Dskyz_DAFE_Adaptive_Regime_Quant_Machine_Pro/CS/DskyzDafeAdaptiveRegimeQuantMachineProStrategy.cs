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

/// <summary>Dskyz DAFE Adaptive Regime Quant Machine Pro trading rules.</summary>
public class DskyzDafeAdaptiveRegimeQuantMachineProStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _maLength;
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<int> _bollingerLength;
	private readonly StrategyParam<decimal> _bollingerMultiplier;
	private readonly StrategyParam<int> _adxPeriod;
	private readonly StrategyParam<decimal> _adxThreshold;
	private readonly StrategyParam<int> _supportResistanceLength;
	private readonly StrategyParam<decimal> _nearAtr;
	private readonly StrategyParam<decimal> _stopAtrMultiplier;
	private readonly StrategyParam<decimal> _profitAtrMultiplier;
	private DateTime _lastTime;
	private Order _pending;
	private ICandleMessage _previous;

	/// <summary>Initializes the strategy parameters.</summary>
	public DskyzDafeAdaptiveRegimeQuantMachineProStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_maLength = Param<int>(nameof(MaLength), 50).SetDisplay(nameof(MaLength), "MaLength calculation length.", "Parameters");
		_atrPeriod = Param<int>(nameof(AtrPeriod), 14).SetDisplay(nameof(AtrPeriod), "AtrPeriod calculation length.", "Parameters");
		_bollingerLength = Param<int>(nameof(BollingerLength), 20).SetDisplay(nameof(BollingerLength), "BollingerLength calculation length.", "Parameters");
		_bollingerMultiplier = Param<decimal>(nameof(BollingerMultiplier), 2m).SetDisplay(nameof(BollingerMultiplier), "BollingerMultiplier threshold.", "Parameters");
		_adxPeriod = Param<int>(nameof(AdxPeriod), 14).SetDisplay(nameof(AdxPeriod), "AdxPeriod calculation length.", "Parameters");
		_adxThreshold = Param<decimal>(nameof(AdxThreshold), 25m).SetDisplay(nameof(AdxThreshold), "AdxThreshold threshold.", "Parameters");
		_supportResistanceLength = Param<int>(nameof(SupportResistanceLength), 20).SetDisplay(nameof(SupportResistanceLength), "SupportResistanceLength calculation length.", "Parameters");
		_nearAtr = Param<decimal>(nameof(NearAtr), 1m).SetDisplay(nameof(NearAtr), "NearAtr threshold.", "Parameters");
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

	/// <summary>MaLength calculation length.</summary>
	public int MaLength
	{
		get => _maLength.Value;
		set => _maLength.Value = value;
	}

	/// <summary>AtrPeriod calculation length.</summary>
	public int AtrPeriod
	{
		get => _atrPeriod.Value;
		set => _atrPeriod.Value = value;
	}

	/// <summary>BollingerLength calculation length.</summary>
	public int BollingerLength
	{
		get => _bollingerLength.Value;
		set => _bollingerLength.Value = value;
	}

	/// <summary>BollingerMultiplier threshold.</summary>
	public decimal BollingerMultiplier
	{
		get => _bollingerMultiplier.Value;
		set => _bollingerMultiplier.Value = value;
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

	/// <summary>SupportResistanceLength calculation length.</summary>
	public int SupportResistanceLength
	{
		get => _supportResistanceLength.Value;
		set => _supportResistanceLength.Value = value;
	}

	/// <summary>NearAtr threshold.</summary>
	public decimal NearAtr
	{
		get => _nearAtr.Value;
		set => _nearAtr.Value = value;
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
		_previous = null;
		_indicators.Clear();
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || MaLength < 1 || AtrPeriod < 1 || BollingerLength < 2 || BollingerMultiplier <= 0m || AdxPeriod < 1 || AdxThreshold < 0m || AdxThreshold > 100m || SupportResistanceLength < 1 || NearAtr <= 0m || StopAtrMultiplier <= 0m || ProfitAtrMultiplier <= 0m)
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
		var ma = Mean("ma", MaLength, candle.ClosePrice); var atr = Atr("atr", AtrPeriod, candle); var adx = Adx(AdxPeriod, candle); var prices = Window("bands", candle.ClosePrice, BollingerLength);
		var highs = Window("high", candle.HighPrice, SupportResistanceLength + 1); var lows = Window("low", candle.LowPrice, SupportResistanceLength + 1); var previous = _previous; _previous = candle;
		if (ma is null || atr is not > 0m || adx is null || prices.Count < BollingerLength || highs.Count < SupportResistanceLength + 1 || previous is null) return;
		var support = lows.Take(SupportResistanceLength).Min(); var resistance = highs.Take(SupportResistanceLength).Max(); var middle = prices.Average(); var deviation = Sd(prices) * BollingerMultiplier;
		var bullish = candle.ClosePrice > candle.OpenPrice && (candle.OpenPrice <= previous.ClosePrice && candle.ClosePrice >= previous.OpenPrice || Math.Min(candle.OpenPrice, candle.ClosePrice) - candle.LowPrice >= 2m * Math.Abs(candle.ClosePrice - candle.OpenPrice));
		var bearish = candle.ClosePrice < candle.OpenPrice && (candle.OpenPrice >= previous.ClosePrice && candle.ClosePrice <= previous.OpenPrice || candle.HighPrice - Math.Max(candle.OpenPrice, candle.ClosePrice) >= 2m * Math.Abs(candle.ClosePrice - candle.OpenPrice));
		var trending = adx >= AdxThreshold;
		var buy = bullish && candle.LowPrice <= support + NearAtr * atr && (trending ? candle.ClosePrice > ma : candle.LowPrice <= middle - deviation);
		var sell = bearish && candle.HighPrice >= resistance - NearAtr * atr && (trending ? candle.ClosePrice < ma : candle.HighPrice >= middle + deviation);
		if (!CanTrade()) return;
		if (Risk(candle.ClosePrice, atr.Value * StopAtrMultiplier, atr.Value * ProfitAtrMultiplier, 0m)) MoveTo(0m);
		else if (buy && Position <= 0m) MoveTo(Volume);
		else if (sell && Position >= 0m) MoveTo(-Volume);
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

	private decimal? Adx(int length, ICandleMessage candle)
	{
		var plus = Di(true, length, candle); var minus = Di(false, length, candle);
		if (plus is null || minus is null) return null;
		return Read(Indicator("adx", () => new SmoothedMovingAverage { Length = length }), plus + minus == 0m ? 0m : 100m * Math.Abs(plus.Value - minus.Value) / (plus.Value + minus.Value), candle.OpenTime);
	}

	private decimal? Di(bool plus, int length, ICandleMessage candle) => ReadCandle(Indicator(plus ? "di+" : "di-", () => plus ? new DiPlus { Length = length } : new DiMinus { Length = length }), candle);

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

	private decimal? Mean(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Average();
	}

	private static decimal Sd(IReadOnlyList<decimal> values)
	{
		var mean = values.Average();
		return (decimal)Math.Sqrt((double)(values.Sum(v => (v - mean) * (v - mean)) / values.Count));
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
