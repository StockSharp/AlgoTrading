namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Produces volume-weighted price boxes without submitting trading orders.</summary>
public class EquivolumeOverlayVolumeBarsStrategy : Strategy
{
	private readonly StrategyParam<int> _volumePeriod;
	private readonly StrategyParam<DataType> _candleType;
	private readonly List<ICandleMessage> _candles = [];
	private DateTime _lastTime;

	/// <summary>Initializes the volume window.</summary>
	public EquivolumeOverlayVolumeBarsStrategy()
	{
		_volumePeriod = Param(nameof(VolumePeriod), 20).SetGreaterThanZero().SetDisplay("Volume Period", "Number of displayed bars and volume-average period", "Volume");
		_candleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Candle time frame", "General");
	}

	/// <summary>Number of displayed bars and period of their volume average.</summary>
	public int VolumePeriod { get => _volumePeriod.Value; set => _volumePeriod.Value = value; }

	/// <summary>Candle time frame.</summary>
	public DataType CandleType { get => _candleType.Value; set => _candleType.Value = value; }

	/// <summary>Mean volume of the displayed finished candles.</summary>
	public decimal LastVolumeAverage => _candles.Count == 0 ? 0m : _candles.Average(c => c.TotalVolume);

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> Security is null ? [] : [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_candles.Clear();
		_lastTime = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		base.OnStarted2(time);
		_candles.Clear();
		_lastTime = default;
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(candle => AcceptCandle(candle)).Start();
		var area = CreateChartArea();
		if (area is not null)
			DrawCandles(area, subscription);
	}

	/// <summary>Accepts a new finished candle; rejects active, duplicate and older observations.</summary>
	public bool AcceptCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return false;
		if (candle.TotalVolume < 0m || candle.HighPrice < candle.LowPrice)
			throw new ArgumentException("Volume and price range must be nonnegative.", nameof(candle));
		_lastTime = candle.OpenTime;
		_candles.Add(candle);
		while (_candles.Count > VolumePeriod)
			_candles.RemoveAt(0);
		return true;
	}

	/// <summary>Returns x, y, width, height and candle direction on a 1000 by 600 canvas.</summary>
	public decimal[][] GetBoxes()
	{
		if (_candles.Count == 0)
			return [];
		var volume = _candles.Sum(c => c.TotalVolume);
		var high = _candles.Max(c => c.HighPrice);
		var low = _candles.Min(c => c.LowPrice);
		var range = high - low;
		var x = 0m;
		var result = new List<decimal[]>();
		foreach (var candle in _candles)
		{
			var width = volume > 0m ? 1000m * candle.TotalVolume / volume : 1000m / _candles.Count;
			var y = range > 0m ? 600m * (high - candle.HighPrice) / range : 300m;
			var height = range > 0m ? 600m * (candle.HighPrice - candle.LowPrice) / range : 0m;
			result.Add([x, y, width, height, Math.Sign(candle.ClosePrice - candle.OpenPrice)]);
			x += width;
		}
		return result.ToArray();
	}

	/// <summary>Renders the latest volume-weighted boxes as a standalone SVG.</summary>
	public string RenderSvg()
	{
		static string Number(decimal number) => number.ToString(CultureInfo.InvariantCulture);
		var svg = new StringBuilder("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 1000 600\">");
		foreach (var box in GetBoxes())
		{
			var color = box[4] > 0m ? "#238443" : box[4] < 0m ? "#cb181d" : "#737373";
			svg.Append($"<rect x=\"{Number(box[0])}\" y=\"{Number(box[1])}\" width=\"{Number(box[2])}\" height=\"{Number(box[3])}\" fill=\"{color}\"/>");
		}
		return svg.Append("</svg>").ToString();
	}
}
