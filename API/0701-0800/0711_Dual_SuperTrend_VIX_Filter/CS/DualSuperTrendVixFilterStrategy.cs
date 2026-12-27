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

/// <summary>Dual SuperTrend VIX Filter trading rules.</summary>
public class DualSuperTrendVixFilterStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _supertrendLength1;
	private readonly StrategyParam<decimal> _supertrendMultiplier1;
	private readonly StrategyParam<int> _supertrendLength2;
	private readonly StrategyParam<decimal> _supertrendMultiplier2;
	private readonly StrategyParam<bool> _useVixFilter;
	private readonly StrategyParam<Security> _vixSecurity;
	private readonly StrategyParam<int> _lookback;
	private readonly StrategyParam<int> _trendPeriod;
	private readonly StrategyParam<decimal> _stdDevMultiplier;
	private readonly StrategyParam<bool> _enableLong;
	private readonly StrategyParam<bool> _enableShort;
	private DateTime _lastTime;
	private Order _pending;
	private readonly Dictionary<SecurityId, ICandleMessage> _latest = new();

	/// <summary>Initializes the strategy parameters.</summary>
	public DualSuperTrendVixFilterStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_supertrendLength1 = Param<int>(nameof(SupertrendLength1), 13).SetDisplay(nameof(SupertrendLength1), "SupertrendLength1 calculation length.", "Parameters");
		_supertrendMultiplier1 = Param<decimal>(nameof(SupertrendMultiplier1), 3.5m).SetDisplay(nameof(SupertrendMultiplier1), "SupertrendMultiplier1 threshold.", "Parameters");
		_supertrendLength2 = Param<int>(nameof(SupertrendLength2), 8).SetDisplay(nameof(SupertrendLength2), "SupertrendLength2 calculation length.", "Parameters");
		_supertrendMultiplier2 = Param<decimal>(nameof(SupertrendMultiplier2), 5m).SetDisplay(nameof(SupertrendMultiplier2), "SupertrendMultiplier2 threshold.", "Parameters");
		_useVixFilter = Param<bool>("UseVixFilter", true).SetDisplay("UseVixFilter", "UseVixFilter switch.", "Parameters");
		_vixSecurity = Param<Security>(nameof(VixSecurity), null).SetDisplay(nameof(VixSecurity), "Required external published input; no price proxy is selected automatically.", "Parameters");
		_lookback = Param<int>(nameof(Lookback), 252).SetDisplay(nameof(Lookback), "Lookback calculation length.", "Parameters");
		_trendPeriod = Param<int>(nameof(TrendPeriod), 10).SetDisplay(nameof(TrendPeriod), "TrendPeriod calculation length.", "Parameters");
		_stdDevMultiplier = Param<decimal>(nameof(StdDevMultiplier), 1m).SetDisplay(nameof(StdDevMultiplier), "StdDevMultiplier threshold.", "Parameters");
		_enableLong = Param<bool>("EnableLong", true).SetDisplay("EnableLong", "EnableLong switch.", "Parameters");
		_enableShort = Param<bool>("EnableShort", true).SetDisplay("EnableShort", "EnableShort switch.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>SupertrendLength1 calculation length.</summary>
	public int SupertrendLength1
	{
		get => _supertrendLength1.Value;
		set => _supertrendLength1.Value = value;
	}

	/// <summary>SupertrendMultiplier1 threshold.</summary>
	public decimal SupertrendMultiplier1
	{
		get => _supertrendMultiplier1.Value;
		set => _supertrendMultiplier1.Value = value;
	}

	/// <summary>SupertrendLength2 calculation length.</summary>
	public int SupertrendLength2
	{
		get => _supertrendLength2.Value;
		set => _supertrendLength2.Value = value;
	}

	/// <summary>SupertrendMultiplier2 threshold.</summary>
	public decimal SupertrendMultiplier2
	{
		get => _supertrendMultiplier2.Value;
		set => _supertrendMultiplier2.Value = value;
	}

	/// <summary>UseVixFilter switch.</summary>
	public bool IsVixFilterUsed
	{
		get => _useVixFilter.Value;
		set => _useVixFilter.Value = value;
	}

	/// <summary>Required external published input; no price proxy is selected automatically.</summary>
	public Security VixSecurity
	{
		get => _vixSecurity.Value;
		set => _vixSecurity.Value = value;
	}

	/// <summary>Lookback calculation length.</summary>
	public int Lookback
	{
		get => _lookback.Value;
		set => _lookback.Value = value;
	}

	/// <summary>TrendPeriod calculation length.</summary>
	public int TrendPeriod
	{
		get => _trendPeriod.Value;
		set => _trendPeriod.Value = value;
	}

	/// <summary>StdDevMultiplier threshold.</summary>
	public decimal StdDevMultiplier
	{
		get => _stdDevMultiplier.Value;
		set => _stdDevMultiplier.Value = value;
	}

	/// <summary>EnableLong switch.</summary>
	public bool IsLongEnabled
	{
		get => _enableLong.Value;
		set => _enableLong.Value = value;
	}

	/// <summary>EnableShort switch.</summary>
	public bool IsShortEnabled
	{
		get => _enableShort.Value;
		set => _enableShort.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		if (!IsVixFilterUsed) return [(Security, CandleType)];
		RequireInput(); return [(Security, CandleType), (VixSecurity, CandleType)];
	}

	private void RequireInput()
	{
		if (VixSecurity is null || Security is null || string.IsNullOrWhiteSpace(VixSecurity.Id) || string.Equals(VixSecurity.Id, Security.Id, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("A distinct external published input security is required.");
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_latest.Clear();

		_indicators.Clear();
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || SupertrendLength1 < 1 || SupertrendLength2 < 1 || SupertrendMultiplier1 <= 0m || SupertrendMultiplier2 <= 0m || Lookback < 2 || TrendPeriod < 1 || StdDevMultiplier < 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		if (IsVixFilterUsed) { RequireInput(); SubscribeCandles(CandleType, true, VixSecurity).Bind(ProcessCandle).Start(); }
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
		ICandleMessage primary, external = null;
		if (!IsVixFilterUsed)
		{
			if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return;
			primary = candle;
		}
		else
		{
			if (candle.State != CandleStates.Finished || _latest.TryGetValue(candle.SecurityId, out var old) && candle.OpenTime <= old.OpenTime) return;
			_latest[candle.SecurityId] = candle;
			if (!_latest.TryGetValue(Security.Id.ToSecurityId(), out primary) || !_latest.TryGetValue(VixSecurity.Id.ToSecurityId(), out external) || primary.OpenTime != external.OpenTime || primary.OpenTime <= _lastTime) return;
		}
		_lastTime = primary.OpenTime;
		var first = Super("first", SupertrendLength1, SupertrendMultiplier1, primary); var second = Super("second", SupertrendLength2, SupertrendMultiplier2, primary);
		var longVix = true; var shortVix = true;
		if (IsVixFilterUsed)
		{
			var values = Window("vix", external.ClosePrice, Math.Max(Lookback, TrendPeriod + 1));
			if (values.Count < Math.Max(Lookback, TrendPeriod + 1)) return;
			var lookback = values.TakeLast(Lookback).ToArray(); var mean = lookback.Average();
			longVix = external.ClosePrice > mean; shortVix = external.ClosePrice > mean + StdDevMultiplier * Sd(lookback) && external.ClosePrice > values[values.Count - 1 - TrendPeriod];
		}
		if (first.line is null || second.line is null || !CanTrade()) return;
		if (Position > 0m && (!first.up || !second.up) || Position < 0m && (first.up || second.up)) MoveTo(0m);
		else if (Position == 0m && IsLongEnabled && first.up && second.up && longVix) MoveTo(Volume);
		else if (Position == 0m && IsShortEnabled && !first.up && !second.up && shortVix) MoveTo(-Volume);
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
