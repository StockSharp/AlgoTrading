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

/// <summary>Double AI Super Trend Trading trading rules.</summary>
public class DoubleAiSuperTrendTradingStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _atrPeriod1;
	private readonly StrategyParam<decimal> _multiplier1;
	private readonly StrategyParam<int> _atrPeriod2;
	private readonly StrategyParam<decimal> _multiplier2;
	private readonly StrategyParam<int> _wmaLength1;
	private readonly StrategyParam<int> _wmaLength2;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Initializes the strategy parameters.</summary>
	public DoubleAiSuperTrendTradingStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_atrPeriod1 = Param<int>(nameof(AtrPeriod1), 10).SetDisplay(nameof(AtrPeriod1), "AtrPeriod1 calculation length.", "Parameters");
		_multiplier1 = Param<decimal>(nameof(Multiplier1), 3m).SetDisplay(nameof(Multiplier1), "Multiplier1 threshold.", "Parameters");
		_atrPeriod2 = Param<int>(nameof(AtrPeriod2), 20).SetDisplay(nameof(AtrPeriod2), "AtrPeriod2 calculation length.", "Parameters");
		_multiplier2 = Param<decimal>(nameof(Multiplier2), 4m).SetDisplay(nameof(Multiplier2), "Multiplier2 threshold.", "Parameters");
		_wmaLength1 = Param<int>(nameof(WmaLength1), 10).SetDisplay(nameof(WmaLength1), "WmaLength1 calculation length.", "Parameters");
		_wmaLength2 = Param<int>(nameof(WmaLength2), 20).SetDisplay(nameof(WmaLength2), "WmaLength2 calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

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

	/// <summary>Multiplier1 threshold.</summary>
	public decimal Multiplier1
	{
		get => _multiplier1.Value;
		set => _multiplier1.Value = value;
	}

	/// <summary>AtrPeriod2 calculation length.</summary>
	public int AtrPeriod2
	{
		get => _atrPeriod2.Value;
		set => _atrPeriod2.Value = value;
	}

	/// <summary>Multiplier2 threshold.</summary>
	public decimal Multiplier2
	{
		get => _multiplier2.Value;
		set => _multiplier2.Value = value;
	}

	/// <summary>WmaLength1 calculation length.</summary>
	public int WmaLength1
	{
		get => _wmaLength1.Value;
		set => _wmaLength1.Value = value;
	}

	/// <summary>WmaLength2 calculation length.</summary>
	public int WmaLength2
	{
		get => _wmaLength2.Value;
		set => _wmaLength2.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;

		_indicators.Clear();
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || AtrPeriod1 < 1 || AtrPeriod2 < 1 || Multiplier1 <= 0m || Multiplier2 <= 0m || WmaLength1 < 1 || WmaLength2 < 1)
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
		var first = Super("first", AtrPeriod1, Multiplier1, candle); var second = Super("second", AtrPeriod2, Multiplier2, candle);
		var price1 = Wma("price1", WmaLength1, candle.ClosePrice); var price2 = Wma("price2", WmaLength2, candle.ClosePrice);
		var line1 = first.line is decimal a ? Wma("line1", WmaLength1, a) : null; var line2 = second.line is decimal b ? Wma("line2", WmaLength2, b) : null;
		if (line1 is null || line2 is null || price1 is null || price2 is null || !CanTrade()) return;
		if (Position > 0m && !first.up || Position < 0m && first.up) MoveTo(0m);
		else if (first.up && second.up && price1 > line1 && price2 > line2 && Position <= 0m) MoveTo(Volume);
		else if (!first.up && !second.up && price1 < line1 && price2 < line2 && Position >= 0m) MoveTo(-Volume);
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

	private decimal? Wma(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Select((v, i) => v * (i + 1)).Sum() / (length * (length + 1m) / 2m);
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

	private (decimal? line, bool up) Super(string key, int length, decimal multiplier, ICandleMessage candle)
	{
		var indicator = (SuperTrend)Indicator(key, () => new SuperTrend { Length = length, Multiplier = multiplier });
		var result = (SuperTrendIndicatorValue)indicator.Process(new CandleIndicatorValue(indicator, candle));
		return indicator.IsFormed && !result.IsEmpty ? (result.GetValue<decimal>(null), result.IsUpTrend) : (null, false);
	}

	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (!_indicators.TryGetValue(key, out var indicator)) _indicators.Add(key, indicator = create());
		return indicator;
	}

}
