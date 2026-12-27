namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Charting;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Daily Play Ace Spectrum with finalized data and explicit inputs.</summary>
public class DailyPlayAceSpectrumStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _lookbackPeriod;
	private DateTime _lastTime;
	private readonly List<(DateTime time, decimal price)> _opens = [];
	private (DateTime time, decimal price)[] _starts = [];
	private readonly List<IChartLineElement> _lines = [];
	private IChartArea _area;

	/// <summary>Initializes the strategy parameters.</summary>
	public DailyPlayAceSpectrumStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_lookbackPeriod = Param<int>(nameof(LookbackPeriod), 20).SetDisplay(nameof(LookbackPeriod), "LookbackPeriod calculation length.", "Parameters");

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

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default; _opens.Clear(); _starts = []; EndTime = default; EndPrice = 0m;
		if (_area is not null) GetChart()?.RemoveArea(_area);
		_area = null; _lines.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		ValidateParameters();
		base.OnStarted2(time);
		SubscribeCandles(CandleType).Bind(c => Evaluate(c)).Start();
	}

	/// <summary>Number of previous opens connected to the latest finished open.</summary>
	public int LineCount => _starts.Length;
	/// <summary>UTC right endpoint shared by all current segments.</summary>
	public DateTime EndTime { get; private set; }
	/// <summary>Opening price at the right endpoint.</summary>
	public decimal EndPrice { get; private set; }
	/// <summary>UTC left endpoint of one chronological segment.</summary>
	public DateTime GetStartTime(int index) => _starts[index].time;
	/// <summary>Opening price at a left endpoint.</summary>
	public decimal GetStartPrice(int index) => _starts[index].price;

	/// <summary>Builds and draws up to LookbackPeriod segments between previous opens and the current open.</summary>
	public bool Evaluate(ICandleMessage candle)
	{
		ValidateParameters();
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return false;
		_lastTime = candle.OpenTime; _starts = _opens.TakeLast(LookbackPeriod).ToArray(); EndTime = candle.OpenTime; EndPrice = candle.OpenPrice;
		_opens.Add((EndTime, EndPrice)); while (_opens.Count > LookbackPeriod) _opens.RemoveAt(0);
		var chart = GetChart();
		if (chart is not null && LineCount > 0)
		{
			_area ??= CreateChartArea();
			while (_lines.Count < LineCount) { var line = chart.CreateLineElement(); chart.AddElement(_area, line); _lines.Add(line); }
			chart.Reset(_lines); var data = chart.CreateData();
			for (var i = 0; i < LineCount; i++)
			{ data.Group(_starts[i].time).Add(_lines[i], (double)_starts[i].price); data.Group(EndTime).Add(_lines[i], (double)EndPrice); }
			chart.Draw(data);
		}
		return LineCount > 0;
	}

	private void ValidateParameters()
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || LookbackPeriod < 1) throw new InvalidOperationException("A positive candle interval and open-price lookback are required.");
	}
}
