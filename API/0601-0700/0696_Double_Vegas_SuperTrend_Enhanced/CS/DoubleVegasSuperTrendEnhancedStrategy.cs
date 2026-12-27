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

/// <summary>Double Vegas SuperTrend Enhanced trading rules.</summary>
public class DoubleVegasSuperTrendEnhancedStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _atrPeriod1;
	private readonly StrategyParam<int> _vegasWindow1;
	private readonly StrategyParam<decimal> _multiplier1;
	private readonly StrategyParam<decimal> _volatilityAdjustment1;
	private readonly StrategyParam<int> _atrPeriod2;
	private readonly StrategyParam<int> _vegasWindow2;
	private readonly StrategyParam<decimal> _multiplier2;
	private readonly StrategyParam<decimal> _volatilityAdjustment2;
	private readonly StrategyParam<string> _tradeDirection;
	private readonly StrategyParam<bool> _useHoldDays;
	private readonly StrategyParam<int> _holdDays;
	private readonly StrategyParam<string> _tPSLCondition;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private DateTime _lastTime;
	private Order _pending;
	private DateTime? _opened;
	private int _holdingSide;

	/// <summary>Initializes the strategy parameters.</summary>
	public DoubleVegasSuperTrendEnhancedStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_atrPeriod1 = Param<int>(nameof(AtrPeriod1), 10).SetDisplay(nameof(AtrPeriod1), "AtrPeriod1 calculation length.", "Parameters");
		_vegasWindow1 = Param<int>(nameof(VegasWindow1), 20).SetDisplay(nameof(VegasWindow1), "VegasWindow1 calculation length.", "Parameters");
		_multiplier1 = Param<decimal>(nameof(Multiplier1), 3m).SetDisplay(nameof(Multiplier1), "Multiplier1 threshold.", "Parameters");
		_volatilityAdjustment1 = Param<decimal>(nameof(VolatilityAdjustment1), 1m).SetDisplay(nameof(VolatilityAdjustment1), "VolatilityAdjustment1 threshold.", "Parameters");
		_atrPeriod2 = Param<int>(nameof(AtrPeriod2), 20).SetDisplay(nameof(AtrPeriod2), "AtrPeriod2 calculation length.", "Parameters");
		_vegasWindow2 = Param<int>(nameof(VegasWindow2), 40).SetDisplay(nameof(VegasWindow2), "VegasWindow2 calculation length.", "Parameters");
		_multiplier2 = Param<decimal>(nameof(Multiplier2), 4m).SetDisplay(nameof(Multiplier2), "Multiplier2 threshold.", "Parameters");
		_volatilityAdjustment2 = Param<decimal>(nameof(VolatilityAdjustment2), 1m).SetDisplay(nameof(VolatilityAdjustment2), "VolatilityAdjustment2 threshold.", "Parameters");
		_tradeDirection = Param<string>(nameof(TradeDirection), "Both").SetDisplay(nameof(TradeDirection), "TradeDirection selection.", "Parameters");
		_useHoldDays = Param<bool>("UseHoldDays", false).SetDisplay("UseHoldDays", "UseHoldDays switch.", "Parameters");
		_holdDays = Param<int>(nameof(HoldDays), 5).SetDisplay(nameof(HoldDays), "HoldDays calculation length.", "Parameters");
		_tPSLCondition = Param<string>(nameof(TPSLCondition), "Both").SetDisplay(nameof(TPSLCondition), "TPSLCondition selection.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 4m).SetDisplay(nameof(TakeProfitPercent), "TakeProfitPercent threshold.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 2m).SetDisplay(nameof(StopLossPercent), "StopLossPercent threshold.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, _) => { var side = Math.Sign(Position); if (side == 0) _opened = null; else if (side != _holdingSide) _opened = CurrentTime; _holdingSide = side; };
		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>AtrPeriod1 calculation length.</summary>
	public int AtrPeriod1
	{
		get => _atrPeriod1.Value;
		set => _atrPeriod1.Value = value;
	}

	/// <summary>VegasWindow1 calculation length.</summary>
	public int VegasWindow1
	{
		get => _vegasWindow1.Value;
		set => _vegasWindow1.Value = value;
	}

	/// <summary>Multiplier1 threshold.</summary>
	public decimal Multiplier1
	{
		get => _multiplier1.Value;
		set => _multiplier1.Value = value;
	}

	/// <summary>VolatilityAdjustment1 threshold.</summary>
	public decimal VolatilityAdjustment1
	{
		get => _volatilityAdjustment1.Value;
		set => _volatilityAdjustment1.Value = value;
	}

	/// <summary>AtrPeriod2 calculation length.</summary>
	public int AtrPeriod2
	{
		get => _atrPeriod2.Value;
		set => _atrPeriod2.Value = value;
	}

	/// <summary>VegasWindow2 calculation length.</summary>
	public int VegasWindow2
	{
		get => _vegasWindow2.Value;
		set => _vegasWindow2.Value = value;
	}

	/// <summary>Multiplier2 threshold.</summary>
	public decimal Multiplier2
	{
		get => _multiplier2.Value;
		set => _multiplier2.Value = value;
	}

	/// <summary>VolatilityAdjustment2 threshold.</summary>
	public decimal VolatilityAdjustment2
	{
		get => _volatilityAdjustment2.Value;
		set => _volatilityAdjustment2.Value = value;
	}

	/// <summary>TradeDirection selection.</summary>
	public string TradeDirection
	{
		get => _tradeDirection.Value;
		set => _tradeDirection.Value = value;
	}

	/// <summary>UseHoldDays switch.</summary>
	public bool IsHoldDaysUsed
	{
		get => _useHoldDays.Value;
		set => _useHoldDays.Value = value;
	}

	/// <summary>HoldDays calculation length.</summary>
	public int HoldDays
	{
		get => _holdDays.Value;
		set => _holdDays.Value = value;
	}

	/// <summary>TPSLCondition selection.</summary>
	public string TPSLCondition
	{
		get => _tPSLCondition.Value;
		set => _tPSLCondition.Value = value;
	}

	/// <summary>TakeProfitPercent threshold.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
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
		_lastTime = default;
		_pending = null;
		_opened = null; _holdingSide = 0;
		_indicators.Clear();
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
		_superStates.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || AtrPeriod1 < 1 || AtrPeriod2 < 1 || VegasWindow1 < 2 || VegasWindow2 < 2 || Multiplier1 <= 0m || Multiplier2 <= 0m || VolatilityAdjustment1 < 0m || VolatilityAdjustment2 < 0m || TradeDirection is not ("Both" or "Long" or "Short") || HoldDays < 1 || TPSLCondition is not ("Both" or "Stop" or "Profit" or "None") || TakeProfitPercent <= 0m || StopLossPercent <= 0m)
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
		var v1 = Window("vegas1", candle.ClosePrice, VegasWindow1); var v2 = Window("vegas2", candle.ClosePrice, VegasWindow2);
		if (v1.Count < VegasWindow1 || v2.Count < VegasWindow2 || v1.Average() <= 0m || v2.Average() <= 0m) return;
		var first = FlexSuper("first", AtrPeriod1, Multiplier1 * (1m + VolatilityAdjustment1 * Sd(v1) / v1.Average()), candle);
		var second = FlexSuper("second", AtrPeriod2, Multiplier2 * (1m + VolatilityAdjustment2 * Sd(v2) / v2.Average()), candle);
		if (first.line is null || second.line is null || !CanTrade()) return;
		var stop = TPSLCondition is "Both" or "Stop" ? _entryPrice * StopLossPercent / 100m : 0m; var profit = TPSLCondition is "Both" or "Profit" ? _entryPrice * TakeProfitPercent / 100m : 0m;
		if (Position != 0m && (Risk(candle.ClosePrice, stop, profit, 0m) || IsHoldDaysUsed && _opened is DateTime opened && CurrentTime - opened >= TimeSpan.FromDays(HoldDays))) MoveTo(0m);
		else if (first.up && second.up && TradeDirection != "Short" && Position <= 0m) MoveTo(Volume);
		else if (!first.up && !second.up && TradeDirection != "Long" && Position >= 0m) MoveTo(-Volume);
		else if (Position > 0m && !first.up && !second.up || Position < 0m && first.up && second.up) MoveTo(0m);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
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

	private readonly Dictionary<string, (decimal upper, decimal lower, decimal close, bool up)> _superStates = new();

	private (decimal? line, bool up) FlexSuper(string key, int length, decimal multiplier, ICandleMessage candle)
	{
		var atr = Atr(key + ":atr", length, candle); if (atr is null) return (null, false);
		var upper = (candle.HighPrice + candle.LowPrice) / 2m + multiplier * atr.Value; var lower = (candle.HighPrice + candle.LowPrice) / 2m - multiplier * atr.Value;
		bool up;
		if (_superStates.TryGetValue(key, out var old))
		{
			upper = upper < old.upper || old.close > old.upper ? upper : old.upper;
			lower = lower > old.lower || old.close < old.lower ? lower : old.lower;
			up = old.up ? candle.ClosePrice > lower : candle.ClosePrice < upper ? false : true;
		}
		else up = candle.ClosePrice >= (candle.HighPrice + candle.LowPrice) / 2m;
		_superStates[key] = (upper, lower, candle.ClosePrice, up); return (up ? lower : upper, up);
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

}
