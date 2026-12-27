namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;
using Ecng.Logging;
using System.Globalization;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Correlation Arrays Strategy with finalized data and explicit inputs.</summary>
public class CorrelationArraysStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _lookbackPeriod;
	private readonly StrategyParam<decimal> _positiveWeak;
	private readonly StrategyParam<decimal> _positiveMedium;
	private readonly StrategyParam<decimal> _positiveStrong;
	private readonly StrategyParam<decimal> _negativeWeak;
	private readonly StrategyParam<decimal> _negativeMedium;
	private readonly StrategyParam<decimal> _negativeStrong;
	private readonly StrategyParam<Security[]> _securities;
	private readonly Dictionary<string, DateTime> _times = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, (DateTime time, decimal price)> _latest = new(StringComparer.OrdinalIgnoreCase);
	private readonly Queue<(DateTime time, decimal[] values)> _samples = new();
	private readonly Dictionary<(string left, string right), double?> _matrix = new();
	private DateTime _lastSampleTime;


	/// <summary>Initializes the strategy parameters.</summary>
	public CorrelationArraysStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_lookbackPeriod = Param<int>(nameof(LookbackPeriod), 100).SetDisplay(nameof(LookbackPeriod), "LookbackPeriod calculation length.", "Parameters");
		_positiveWeak = Param<decimal>(nameof(PositiveWeak), 0.3m).SetDisplay(nameof(PositiveWeak), "PositiveWeak threshold.", "Parameters");
		_positiveMedium = Param<decimal>(nameof(PositiveMedium), 0.5m).SetDisplay(nameof(PositiveMedium), "PositiveMedium threshold.", "Parameters");
		_positiveStrong = Param<decimal>(nameof(PositiveStrong), 0.7m).SetDisplay(nameof(PositiveStrong), "PositiveStrong threshold.", "Parameters");
		_negativeWeak = Param<decimal>(nameof(NegativeWeak), -0.3m).SetDisplay(nameof(NegativeWeak), "NegativeWeak threshold.", "Parameters");
		_negativeMedium = Param<decimal>(nameof(NegativeMedium), -0.5m).SetDisplay(nameof(NegativeMedium), "NegativeMedium threshold.", "Parameters");
		_negativeStrong = Param<decimal>(nameof(NegativeStrong), -0.7m).SetDisplay(nameof(NegativeStrong), "NegativeStrong threshold.", "Parameters");
		_securities = Param<Security[]>(nameof(Securities), []).SetDisplay(nameof(Securities), "One to six unique securities; empty selects the strategy security.", "Parameters");

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>LookbackPeriod calculation length.</summary>
	public int LookbackPeriod
	{
		get => _lookbackPeriod.Value;
		set => _lookbackPeriod.Value = value;
	}

	/// <summary>PositiveWeak threshold.</summary>
	public decimal PositiveWeak
	{
		get => _positiveWeak.Value;
		set => _positiveWeak.Value = value;
	}

	/// <summary>PositiveMedium threshold.</summary>
	public decimal PositiveMedium
	{
		get => _positiveMedium.Value;
		set => _positiveMedium.Value = value;
	}

	/// <summary>PositiveStrong threshold.</summary>
	public decimal PositiveStrong
	{
		get => _positiveStrong.Value;
		set => _positiveStrong.Value = value;
	}

	/// <summary>NegativeWeak threshold.</summary>
	public decimal NegativeWeak
	{
		get => _negativeWeak.Value;
		set => _negativeWeak.Value = value;
	}

	/// <summary>NegativeMedium threshold.</summary>
	public decimal NegativeMedium
	{
		get => _negativeMedium.Value;
		set => _negativeMedium.Value = value;
	}

	/// <summary>NegativeStrong threshold.</summary>
	public decimal NegativeStrong
	{
		get => _negativeStrong.Value;
		set => _negativeStrong.Value = value;
	}

	/// <summary>One to six unique securities; empty selects the strategy security.</summary>
	public Security[] Securities
	{
		get => _securities.Value;
		set => _securities.Value = value;
	}

	/// <summary>UTC timestamp of the latest complete matrix snapshot.</summary>
	public DateTime? SnapshotTime { get; private set; }

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => GetSelections().Select(sec => (sec, CandleType));

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted(); _times.Clear(); _latest.Clear(); _samples.Clear(); _matrix.Clear();
		_lastSampleTime = default; SnapshotTime = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		ValidateParameters(); var selected = GetSelections(); base.OnStarted2(time);
		foreach (var security in selected) SubscribeCandles(CandleType, true, security).Bind(c => Evaluate(security, c)).Start();
	}

	/// <summary>Accepts one selected security candle and publishes only complete same-time correlation windows.</summary>
	public bool Evaluate(Security security, ICandleMessage candle)
	{
		ValidateParameters(); var selected = GetSelections();
		if (!selected.Any(sec => string.Equals(sec.Id, security.Id, StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("The security is not selected.");
		if (candle.State != CandleStates.Finished || candle.SecurityId != security.Id.ToSecurityId()
			|| _times.TryGetValue(security.Id, out var previous) && candle.OpenTime <= previous) return false;
		_times[security.Id] = candle.OpenTime;
		_latest[security.Id] = (candle.OpenTime, candle.ClosePrice);
		if (selected.Any(sec => !_latest.TryGetValue(sec.Id, out var value) || value.time != candle.OpenTime) || candle.OpenTime <= _lastSampleTime) return false;
		_lastSampleTime = candle.OpenTime; _samples.Enqueue((candle.OpenTime, selected.Select(sec => _latest[sec.Id].price).ToArray()));
		while (_samples.Count > LookbackPeriod) _samples.Dequeue();
		if (_samples.Count != LookbackPeriod) return false;
		var rows = _samples.ToArray();
		_matrix.Clear();
		for (var i = 0; i < selected.Length; i++)
		{
			var left = selected[i].Id.ToUpperInvariant(); var x = rows.Select(r => (double)r.values[i]).ToArray();
			for (var j = 0; j < selected.Length; j++)
			{
				var right = selected[j].Id.ToUpperInvariant(); _matrix[(left, right)] = Correlate(x, rows.Select(r => (double)r.values[j]).ToArray());
				this.AddInfoLog("Correlation {0}/{1}: {2}, level {3}", left, right, Format(_matrix[(left, right)]), GetLevel(selected[i], selected[j]));
			}
		}
		SnapshotTime = candle.OpenTime; return true;
	}

	/// <summary>Latest Pearson correlation, or null before formation or for a constant column.</summary>
	public double? GetCorrelation(Security left, Security right) => _matrix.GetValueOrDefault((left.Id.ToUpperInvariant(), right.Id.ToUpperInvariant()));

	/// <summary>Signed threshold strength from minus three through three; null means undefined.</summary>
	public int? GetLevel(Security left, Security right)
	{
		if (GetCorrelation(left, right) is not double value) return null;
		return value >= (double)PositiveStrong ? 3 : value >= (double)PositiveMedium ? 2 : value >= (double)PositiveWeak ? 1
			: value <= (double)NegativeStrong ? -3 : value <= (double)NegativeMedium ? -2 : value <= (double)NegativeWeak ? -1 : 0;
	}

	private static string Format(double? value) => value?.ToString("0.000000", CultureInfo.InvariantCulture) ?? "undefined";

	private static double? Correlate(double[] x, double[] y)
	{
		var xm = x.Average(); var ym = y.Average(); var xx = 0.0; var yy = 0.0; var xy = 0.0;
		for (var i = 0; i < x.Length; i++) { var dx = x[i] - xm; var dy = y[i] - ym; xx += dx * dx; yy += dy * dy; xy += dx * dy; }
		return xx > 0 && yy > 0 ? Math.Clamp(xy / Math.Sqrt(xx * yy), -1, 1) : null;
	}

	private void ValidateParameters()
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || LookbackPeriod < 2 || !(0m < PositiveWeak && PositiveWeak < PositiveMedium && PositiveMedium < PositiveStrong && PositiveStrong <= 1m) || !(-1m <= NegativeStrong && NegativeStrong < NegativeMedium && NegativeMedium < NegativeWeak && NegativeWeak < 0m))
			throw new InvalidOperationException("A positive candle interval, lookback of at least two and ordered correlation thresholds in [-1,1] are required.");
	}

	private Security[] GetSelections()
	{
		if (Securities is null) throw new InvalidOperationException("Securities cannot be null; an empty selection uses the primary security.");
		var selected = Securities.Length == 0 ? new[] { Security } : Securities;
		if (selected.Length > 6 || selected.Any(sec => sec is null || string.IsNullOrWhiteSpace(sec.Id))
			|| selected.Select(sec => sec.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != selected.Length)
			throw new InvalidOperationException("Select one to six securities with distinct nonempty IDs.");
		return selected;
	}
}
