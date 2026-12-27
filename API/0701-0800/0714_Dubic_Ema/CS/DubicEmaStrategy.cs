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

/// <summary>Dubic Ema trading rules.</summary>
public class DubicEmaStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _emaLength;
	private readonly StrategyParam<int> _rangeLength;
	private readonly StrategyParam<decimal> _minimumRangeAtr;
	private readonly StrategyParam<decimal> _minimumAtrPercent;
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<bool> _isSarEnabled;
	private readonly StrategyParam<string> _stopMode;
	private readonly StrategyParam<decimal> _stopAtrMultiplier;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public DubicEmaStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_emaLength = Param<int>(nameof(EmaLength), 20).SetDisplay(nameof(EmaLength), "EmaLength calculation length.", "Parameters");
		_rangeLength = Param<int>(nameof(RangeLength), 20).SetDisplay(nameof(RangeLength), "RangeLength calculation length.", "Parameters");
		_minimumRangeAtr = Param<decimal>(nameof(MinimumRangeAtr), 1m).SetDisplay(nameof(MinimumRangeAtr), "MinimumRangeAtr threshold.", "Parameters");
		_minimumAtrPercent = Param<decimal>(nameof(MinimumAtrPercent), 0m).SetDisplay(nameof(MinimumAtrPercent), "MinimumAtrPercent threshold.", "Parameters");
		_atrPeriod = Param<int>(nameof(AtrPeriod), 14).SetDisplay(nameof(AtrPeriod), "AtrPeriod calculation length.", "Parameters");
		_isSarEnabled = Param<bool>(nameof(IsSarEnabled), false).SetDisplay(nameof(IsSarEnabled), "IsSarEnabled switch.", "Parameters");
		_stopMode = Param<string>(nameof(StopMode), "ATR").SetDisplay(nameof(StopMode), "StopMode selection.", "Parameters");
		_stopAtrMultiplier = Param<decimal>(nameof(StopAtrMultiplier), 2m).SetDisplay(nameof(StopAtrMultiplier), "StopAtrMultiplier threshold.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 2m).SetDisplay(nameof(StopLossPercent), "StopLossPercent threshold.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 4m).SetDisplay(nameof(TakeProfitPercent), "TakeProfitPercent threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>EmaLength calculation length.</summary>
	public int EmaLength
	{
		get => _emaLength.Value;
		set => _emaLength.Value = value;
	}

	/// <summary>RangeLength calculation length.</summary>
	public int RangeLength
	{
		get => _rangeLength.Value;
		set => _rangeLength.Value = value;
	}

	/// <summary>MinimumRangeAtr threshold.</summary>
	public decimal MinimumRangeAtr
	{
		get => _minimumRangeAtr.Value;
		set => _minimumRangeAtr.Value = value;
	}

	/// <summary>MinimumAtrPercent threshold.</summary>
	public decimal MinimumAtrPercent
	{
		get => _minimumAtrPercent.Value;
		set => _minimumAtrPercent.Value = value;
	}

	/// <summary>AtrPeriod calculation length.</summary>
	public int AtrPeriod
	{
		get => _atrPeriod.Value;
		set => _atrPeriod.Value = value;
	}

	/// <summary>IsSarEnabled switch.</summary>
	public bool IsSarEnabled
	{
		get => _isSarEnabled.Value;
		set => _isSarEnabled.Value = value;
	}

	/// <summary>StopMode selection.</summary>
	public string StopMode
	{
		get => _stopMode.Value;
		set => _stopMode.Value = value;
	}

	/// <summary>StopAtrMultiplier threshold.</summary>
	public decimal StopAtrMultiplier
	{
		get => _stopAtrMultiplier.Value;
		set => _stopAtrMultiplier.Value = value;
	}

	/// <summary>StopLossPercent threshold.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <summary>TakeProfitPercent threshold.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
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
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || EmaLength < 1 || RangeLength < 1 || MinimumRangeAtr < 0m || MinimumAtrPercent < 0m || AtrPeriod < 1 || StopMode is not ("ATR" or "Fixed") || StopAtrMultiplier <= 0m || StopLossPercent <= 0m || TakeProfitPercent <= 0m)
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
		var high = Ema("highEma", EmaLength, candle.HighPrice, candle.OpenTime); var low = Ema("lowEma", EmaLength, candle.LowPrice, candle.OpenTime); var atr = Atr("atr", AtrPeriod, candle);
		var highs = Window("high", candle.HighPrice, RangeLength); var lows = Window("low", candle.LowPrice, RangeLength); var sar = IsSarEnabled ? ReadCandle(Indicator("sar", () => new ParabolicSar()), candle) : null;
		if (high is null || low is null || atr is not > 0m || highs.Count < RangeLength || IsSarEnabled && sar is null || !CanTrade()) return;
		var stop = StopMode == "ATR" ? atr.Value * StopAtrMultiplier : _entryPrice * StopLossPercent / 100m;
		if (Risk(candle.ClosePrice, stop, _entryPrice * TakeProfitPercent / 100m, 0m) || IsSarEnabled && (Position > 0m && candle.ClosePrice <= sar || Position < 0m && candle.ClosePrice >= sar)) { MoveTo(0m); return; }
		if (candle.ClosePrice <= 0m || atr * 100m / candle.ClosePrice < MinimumAtrPercent || highs.Max() - lows.Min() < MinimumRangeAtr * atr) return;
		if (candle.ClosePrice > high && Position <= 0m) MoveTo(Volume);
		else if (candle.ClosePrice < low && Position >= 0m) MoveTo(-Volume);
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

	private IChartArea _priceArea;
	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (_indicators.TryGetValue(key, out var indicator))
			return indicator;

		indicator = create();
		_indicators.Add(key, indicator);
		if (_priceArea is { } area && key is "highEma" or "lowEma")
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

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private static decimal? ReadCandle(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(new CandleIndicatorValue(indicator, candle));
		return indicator.IsFormed && !value.IsEmpty ? value.GetValue<decimal>() : null;
	}

	private decimal? Atr(string key, int length, ICandleMessage candle) => ReadCandle(Indicator(key, () => new AverageTrueRange { Length = length }), candle);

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

}
