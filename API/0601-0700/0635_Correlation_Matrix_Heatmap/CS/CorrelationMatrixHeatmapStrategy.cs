namespace StockSharp.Samples.Strategies;

using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;
using Ecng.Logging;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Correlation Matrix Heatmap Strategy</summary>
public class CorrelationMatrixHeatmapStrategy : Strategy
{
	private readonly StrategyParam<Security[]> _securities;
	private readonly StrategyParam<int> _smoothingLength;
	private readonly StrategyParam<int> _correlationLength;
	private readonly StrategyParam<DataType> _candleType;
	private readonly Dictionary<string, Queue<decimal>> _prices = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, DateTime> _times = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, (DateTime time, decimal price)> _latest = new(StringComparer.OrdinalIgnoreCase);
	private readonly Queue<(DateTime time, decimal[] values)> _samples = new();
	private readonly Dictionary<(string left, string right), double?> _matrix = new();
	private readonly Dictionary<string, double?> _timeCorrelations = new(StringComparer.OrdinalIgnoreCase);
	private DateTime _lastSampleTime;

	/// <summary>UTC timestamp of the latest complete, formed matrix snapshot.</summary>
	public DateTime? SnapshotTime { get; private set; }

	/// <summary>Initializes the strategy parameters.</summary>
	public CorrelationMatrixHeatmapStrategy()
	{
		_securities = Param<Security[]>(nameof(Securities), []).SetDisplay(nameof(Securities), "Up to seven selected securities; empty selects the primary.", "Parameters");
		_smoothingLength = Param<int>(nameof(SmoothingLength), 5).SetDisplay(nameof(SmoothingLength), "Per-security close SMA window.", "Parameters");
		_correlationLength = Param<int>(nameof(CorrelationLength), 20).SetDisplay(nameof(CorrelationLength), "Synchronized smoothed-price correlation window.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");

	}

	/// <summary>Up to seven selected securities; empty selects the primary.</summary>
	public Security[] Securities
	{
		get => _securities.Value;
		set => _securities.Value = value;
	}

	/// <summary>Per-security close SMA window.</summary>
	public int SmoothingLength
	{
		get => _smoothingLength.Value;
		set => _smoothingLength.Value = value;
	}

	/// <summary>Synchronized smoothed-price correlation window.</summary>
	public int CorrelationLength
	{
		get => _correlationLength.Value;
		set => _correlationLength.Value = value;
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
		base.OnReseted(); _prices.Clear(); _times.Clear(); _latest.Clear(); _samples.Clear(); _matrix.Clear(); _timeCorrelations.Clear();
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
		if (!_prices.TryGetValue(security.Id, out var prices)) _prices.Add(security.Id, prices = new Queue<decimal>());
		prices.Enqueue(candle.ClosePrice); while (prices.Count > SmoothingLength) prices.Dequeue();
		if (prices.Count != SmoothingLength) return false;
		_latest[security.Id] = (candle.OpenTime, prices.Average());
		if (selected.Any(sec => !_latest.TryGetValue(sec.Id, out var value) || value.time != candle.OpenTime) || candle.OpenTime <= _lastSampleTime) return false;
		_lastSampleTime = candle.OpenTime; _samples.Enqueue((candle.OpenTime, selected.Select(sec => _latest[sec.Id].price).ToArray()));
		while (_samples.Count > CorrelationLength) _samples.Dequeue();
		if (_samples.Count != CorrelationLength) return false;
		var rows = _samples.ToArray(); var time = rows.Select(r => (r.time - rows[0].time).TotalSeconds).ToArray();
		_matrix.Clear(); _timeCorrelations.Clear();
		for (var i = 0; i < selected.Length; i++)
		{
			var left = selected[i].Id.ToUpperInvariant(); var x = rows.Select(r => (double)r.values[i]).ToArray();
			_timeCorrelations[left] = Correlate(time, x);
			this.AddInfoLog("UTC time correlation {0}: {1}", left, Format(_timeCorrelations[left]));
			for (var j = 0; j < selected.Length; j++)
			{
				var right = selected[j].Id.ToUpperInvariant(); _matrix[(left, right)] = Correlate(x, rows.Select(r => (double)r.values[j]).ToArray());
				this.AddInfoLog("Correlation {0}/{1}: {2}", left, right, Format(_matrix[(left, right)]));
			}
		}
		SnapshotTime = candle.OpenTime; return true;
	}

	/// <summary>Latest Pearson correlation, or null before formation or for a constant column.</summary>
	public double? GetCorrelation(Security left, Security right) => _matrix.GetValueOrDefault((left.Id.ToUpperInvariant(), right.Id.ToUpperInvariant()));

	/// <summary>Correlation of synchronized prices with actual elapsed UTC seconds.</summary>
	public double? GetTimeCorrelation(Security security) => _timeCorrelations.GetValueOrDefault(security.Id);

	private static string Format(double? value) => value?.ToString("0.000000", CultureInfo.InvariantCulture) ?? "undefined";

	private static double? Correlate(double[] x, double[] y)
	{
		var xm = x.Average(); var ym = y.Average(); var xx = 0.0; var yy = 0.0; var xy = 0.0;
		for (var i = 0; i < x.Length; i++) { var dx = x[i] - xm; var dy = y[i] - ym; xx += dx * dx; yy += dy * dy; xy += dx * dy; }
		return xx > 0 && yy > 0 ? Math.Clamp(xy / Math.Sqrt(xx * yy), -1, 1) : null;
	}

	private void ValidateParameters()
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || SmoothingLength < 1 || CorrelationLength < 2)
			throw new InvalidOperationException("A positive candle interval, smoothing length and correlation length of at least two are required.");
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
