namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Dominance percentages rendered as a reproducible, nonoverlapping tag-cloud layout.</summary>
public class DominanceTagcloudStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<Security[]> _securities;
	private readonly StrategyParam<int> _seed;
	private readonly StrategyParam<decimal> _canvasWidth;
	private readonly StrategyParam<decimal> _canvasHeight;
	private readonly StrategyParam<decimal> _fillRatio;
	private readonly Dictionary<string, ICandleMessage> _latest = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, decimal[]> _boxes = new(StringComparer.OrdinalIgnoreCase);
	/// <summary>UTC time of the latest synchronized dominance snapshot.</summary>
	public DateTime SnapshotTime { get; private set; }

	/// <summary>Initializes the strategy parameters.</summary>
	public DominanceTagcloudStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_securities = Param<Security[]>(nameof(Securities), []).SetDisplay(nameof(Securities), "Explicit securities publishing dominance percentages.", "Parameters");
		_seed = Param<int>(nameof(Seed), 17).SetDisplay(nameof(Seed), "Seed calculation length.", "Parameters");
		_canvasWidth = Param<decimal>(nameof(CanvasWidth), 1000m).SetDisplay(nameof(CanvasWidth), "CanvasWidth threshold.", "Parameters");
		_canvasHeight = Param<decimal>(nameof(CanvasHeight), 600m).SetDisplay(nameof(CanvasHeight), "CanvasHeight threshold.", "Parameters");
		_fillRatio = Param<decimal>(nameof(FillRatio), 0.65m).SetDisplay(nameof(FillRatio), "FillRatio threshold.", "Parameters");

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Explicit securities publishing dominance percentages.</summary>
	public Security[] Securities
	{
		get => _securities.Value;
		set => _securities.Value = value;
	}

	/// <summary>Seed calculation length.</summary>
	public int Seed
	{
		get => _seed.Value;
		set => _seed.Value = value;
	}

	/// <summary>CanvasWidth threshold.</summary>
	public decimal CanvasWidth
	{
		get => _canvasWidth.Value;
		set => _canvasWidth.Value = value;
	}

	/// <summary>CanvasHeight threshold.</summary>
	public decimal CanvasHeight
	{
		get => _canvasHeight.Value;
		set => _canvasHeight.Value = value;
	}

	/// <summary>FillRatio threshold.</summary>
	public decimal FillRatio
	{
		get => _fillRatio.Value;
		set => _fillRatio.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		Validate(); return Securities.Select(s => (s, CandleType)).ToArray();
	}

	private void Validate()
	{
		if (Securities is null || Securities.Length < 1 || Securities.Length > 20 || Securities.Any(s => s is null || string.IsNullOrWhiteSpace(s.Id)) || Securities.Select(s => s.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Securities.Length || CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || CanvasWidth <= 0m || CanvasHeight <= 0m || FillRatio <= 0m || FillRatio > 1m) throw new InvalidOperationException("Explicit dominance securities, positive canvas dimensions and a fill ratio in (0,1] are required.");
	}

	/// <inheritdoc />
	protected override void OnReseted() { base.OnReseted(); _latest.Clear(); _boxes.Clear(); SnapshotTime = default; }

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		Validate(); base.OnStarted2(time);
		foreach (var security in Securities) SubscribeCandles(CandleType, true, security).Bind(c => Evaluate(security, c)).Start();
	}

	/// <summary>Accepts a finished percentage observation; returns true only for a new synchronized layout.</summary>
	public bool Evaluate(Security security, ICandleMessage candle)
	{
		Validate();
		if (candle.State != CandleStates.Finished || !Securities.Any(s => string.Equals(s.Id, security.Id, StringComparison.OrdinalIgnoreCase)) || _latest.TryGetValue(security.Id, out var old) && candle.OpenTime <= old.OpenTime) return false;
		if (candle.ClosePrice < 0m || candle.ClosePrice > 100m) throw new InvalidOperationException("Dominance must be a percentage in [0,100].");
		_latest[security.Id] = candle;
		if (Securities.Any(s => !_latest.TryGetValue(s.Id, out var observation) || observation.OpenTime != candle.OpenTime) || candle.OpenTime <= SnapshotTime) return false;
		if (Securities.Sum(s => _latest[s.Id].ClosePrice) > 100m) throw new InvalidOperationException("Dominance shares cannot sum above 100 percent.");
		var ordered = Securities.OrderByDescending(s => _latest[s.Id].ClosePrice).ThenBy(s => s.Id, StringComparer.Ordinal).ToArray();
		for (var scale = 1m; scale > .001m; scale *= .8m)
		{
			var random = new Random(Seed); _boxes.Clear(); var complete = true;
			foreach (var item in ordered)
			{
				var fraction = Convert.ToDecimal(Math.Sqrt((double)(FillRatio * _latest[item.Id].ClosePrice / 100m))) * scale;
				var width = CanvasWidth * fraction; var height = CanvasHeight * fraction; var placed = false;
				for (var attempt = 0; attempt < 512; attempt++)
				{
					var x = Convert.ToDecimal(random.NextDouble()) * (CanvasWidth - width); var y = Convert.ToDecimal(random.NextDouble()) * (CanvasHeight - height);
					if (_boxes.Values.Any(b => x < b[0] + b[2] && x + width > b[0] && y < b[1] + b[3] && y + height > b[1])) continue;
					_boxes[item.Id] = [x, y, width, height]; placed = true; break;
				}
				if (!placed) { complete = false; break; }
			}
			if (complete) { SnapshotTime = candle.OpenTime; return true; }
		}
		throw new InvalidOperationException("The tag cloud could not be packed.");
	}

	/// <summary>Returns a copy of the latest x, y, width and height for the requested dominance symbol.</summary>
	public decimal[] GetBox(Security security) => _boxes.TryGetValue(security.Id, out var box) ? (decimal[])box.Clone() : [];

	/// <summary>Returns a standalone SVG tag cloud for the latest synchronized snapshot.</summary>
	public string RenderSvg()
	{
		string Number(decimal value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
		var svg = new System.Text.StringBuilder($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Number(CanvasWidth)} {Number(CanvasHeight)}\">");
		foreach (var security in Securities.OrderBy(s => s.Id, StringComparer.Ordinal))
		{
			if (!_boxes.TryGetValue(security.Id, out var box)) continue;
			var label = System.Security.SecurityElement.Escape(security.Code ?? security.Id);
			svg.Append($"<g><rect x=\"{Number(box[0])}\" y=\"{Number(box[1])}\" width=\"{Number(box[2])}\" height=\"{Number(box[3])}\" fill=\"#245a81\" stroke=\"white\"/><text x=\"{Number(box[0] + box[2] / 2m)}\" y=\"{Number(box[1] + box[3] / 2m)}\" fill=\"white\" text-anchor=\"middle\" font-size=\"{Number(Math.Min(24m, box[3] / 3m))}\">{label} {Number(_latest[security.Id].ClosePrice)}%</text></g>");
		}
		return svg.Append("</svg>").ToString();
	}
}
