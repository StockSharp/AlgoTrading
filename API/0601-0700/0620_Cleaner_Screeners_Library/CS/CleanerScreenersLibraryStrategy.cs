namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;
using Ecng.Logging;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Cleaner Screeners Library</summary>
public class CleanerScreenersLibraryStrategy : Strategy
{
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<decimal> _strongThreshold;
	private readonly StrategyParam<decimal> _weakThreshold;
	private readonly StrategyParam<Security[]> _securities;
	private readonly StrategyParam<DataType> _candleType;
	private readonly Dictionary<string, RelativeStrengthIndex> _indicators = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, DateTime> _times = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, decimal> _values = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Initializes the strategy parameters.</summary>
	public CleanerScreenersLibraryStrategy()
	{
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "Per-security Wilder RSI length.", "Parameters");
		_strongThreshold = Param<decimal>(nameof(StrongThreshold), 70m).SetDisplay(nameof(StrongThreshold), "RSI threshold for a strong rating.", "Parameters");
		_weakThreshold = Param<decimal>(nameof(WeakThreshold), 60m).SetDisplay(nameof(WeakThreshold), "RSI threshold for a weak positive rating.", "Parameters");
		_securities = Param<Security[]>(nameof(Securities), []).SetDisplay(nameof(Securities), "Up to seven securities; empty selects the primary security.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");

	}

	/// <summary>Per-security Wilder RSI length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>RSI threshold for a strong rating.</summary>
	public decimal StrongThreshold
	{
		get => _strongThreshold.Value;
		set => _strongThreshold.Value = value;
	}

	/// <summary>RSI threshold for a weak positive rating.</summary>
	public decimal WeakThreshold
	{
		get => _weakThreshold.Value;
		set => _weakThreshold.Value = value;
	}

	/// <summary>Up to seven securities; empty selects the primary security.</summary>
	public Security[] Securities
	{
		get => _securities.Value;
		set => _securities.Value = value;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => GetSelections().Select(sec => (sec, CandleType));

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted(); _indicators.Clear(); _times.Clear(); _values.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		ValidateParameters(); var selected = GetSelections(); base.OnStarted2(time);
		foreach (var security in selected) SubscribeCandles(CandleType, true, security).Bind(c => Evaluate(security, c)).Start();
	}

	/// <summary>Updates one selected security from its own new finished candle; returns formed RSI.</summary>
	public decimal? Evaluate(Security security, ICandleMessage candle)
	{
		ValidateParameters();
		if (!GetSelections().Any(sec => string.Equals(sec.Id, security.Id, StringComparison.OrdinalIgnoreCase)))
			throw new InvalidOperationException("The security is not selected.");
		if (candle.State != CandleStates.Finished || candle.SecurityId != security.Id.ToSecurityId()
			|| _times.TryGetValue(security.Id, out var last) && candle.OpenTime <= last) return null;
		_times[security.Id] = candle.OpenTime;
		if (!_indicators.TryGetValue(security.Id, out var indicator)) _indicators.Add(security.Id, indicator = new RelativeStrengthIndex { Length = RsiLength });
		var result = indicator.Process(new DecimalIndicatorValue(indicator, candle.ClosePrice, candle.OpenTime) { IsFinal = true });
		if (!indicator.IsFormed || result.IsEmpty) return null;
		_values[security.Id] = result.GetValue<decimal>();
		this.AddInfoLog("{0}: RSI={1}; side={2}; strong={3}", security.Id, _values[security.Id], GetSignal(security), IsStrong(security));
		return _values[security.Id];
	}

	/// <summary>Last formed RSI for a security, or null before its own warmup.</summary>
	public decimal? GetRsi(Security security) => _values.TryGetValue(security.Id, out var value) ? value : null;

	/// <summary>Buy at or above the weak threshold, sell at or below its symmetric lower threshold; null is neutral.</summary>
	public Sides? GetSignal(Security security)
	{
		var rsi = GetRsi(security);
		return rsi >= WeakThreshold ? Sides.Buy : rsi <= 100m - WeakThreshold ? Sides.Sell : null;
	}

	/// <summary>Whether the selected security is at or beyond either symmetric strong threshold.</summary>
	public bool IsStrong(Security security) => GetRsi(security) is decimal rsi && (rsi >= StrongThreshold || rsi <= 100m - StrongThreshold);

	private void ValidateParameters()
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || RsiLength < 1 || WeakThreshold <= 50m || StrongThreshold < WeakThreshold || StrongThreshold > 100m)
			throw new InvalidOperationException("A positive candle interval, RSI length and 50 < weak <= strong <= 100 thresholds are required.");
	}

	private Security[] GetSelections()
	{
		if (Securities is null) throw new InvalidOperationException("Securities cannot be null; an empty selection uses the primary security.");
		var selected = Securities.Length == 0 ? new[] { Security } : Securities;
		if (selected.Length > 7 || selected.Any(sec => sec is null || string.IsNullOrWhiteSpace(sec.Id))
			|| selected.Select(sec => sec.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != selected.Length)
			throw new InvalidOperationException("Select one to seven securities with distinct nonempty IDs.");
		return selected;
	}
}
