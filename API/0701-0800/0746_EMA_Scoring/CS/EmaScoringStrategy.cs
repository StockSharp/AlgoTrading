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

/// <summary>EMA Scoring trading rules.</summary>
public class EmaScoringStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _emaLength1;
	private readonly StrategyParam<int> _emaLength2;
	private readonly StrategyParam<int> _emaLength3;
	private readonly StrategyParam<int> _scoreThreshold;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previous1;
	private decimal? _previous2;
	private decimal? _previous3;
	private int? _previousScore;

	/// <summary>Initializes the strategy parameters.</summary>
	public EmaScoringStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_emaLength1 = Param<int>(nameof(EmaLength1), 21).SetDisplay(nameof(EmaLength1), "EmaLength1 calculation length.", "Parameters");
		_emaLength2 = Param<int>(nameof(EmaLength2), 50).SetDisplay(nameof(EmaLength2), "EmaLength2 calculation length.", "Parameters");
		_emaLength3 = Param<int>(nameof(EmaLength3), 100).SetDisplay(nameof(EmaLength3), "EmaLength3 calculation length.", "Parameters");
		_scoreThreshold = Param<int>(nameof(ScoreThreshold), 4).SetDisplay(nameof(ScoreThreshold), "ScoreThreshold calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>EmaLength1 calculation length.</summary>
	public int EmaLength1
	{
		get => _emaLength1.Value;
		set => _emaLength1.Value = value;
	}

	/// <summary>EmaLength2 calculation length.</summary>
	public int EmaLength2
	{
		get => _emaLength2.Value;
		set => _emaLength2.Value = value;
	}

	/// <summary>EmaLength3 calculation length.</summary>
	public int EmaLength3
	{
		get => _emaLength3.Value;
		set => _emaLength3.Value = value;
	}

	/// <summary>ScoreThreshold calculation length.</summary>
	public int ScoreThreshold
	{
		get => _scoreThreshold.Value;
		set => _scoreThreshold.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previous1 = _previous2 = _previous3 = null;
		_previousScore = null;
		_priceArea = null;
		_indicators.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || EmaLength1 < 1 || EmaLength2 < 1 || EmaLength3 < 1 || ScoreThreshold < 1 || ScoreThreshold > 6)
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
		var a = Ema("first", EmaLength1, candle.ClosePrice, candle.OpenTime); var b = Ema("second", EmaLength2, candle.ClosePrice, candle.OpenTime); var c = Ema("third", EmaLength3, candle.ClosePrice, candle.OpenTime);
		if (a is null || b is null || c is null) return;
		int? score = _previous1 is null ? null : Math.Sign(a.Value - b.Value) + Math.Sign(a.Value - c.Value) + Math.Sign(b.Value - c.Value) + Math.Sign(a.Value - _previous1.Value) + Math.Sign(b.Value - _previous2.Value) + Math.Sign(c.Value - _previous3.Value);
		var before = _previousScore; _previous1 = a; _previous2 = b; _previous3 = c; _previousScore = score;
		if (!CanTrade() || before is null || score is null) return;
		if (before < ScoreThreshold && score >= ScoreThreshold && Position <= 0m) MoveTo(Volume);
		else if (before > -ScoreThreshold && score <= -ScoreThreshold && Position >= 0m) MoveTo(-Volume);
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

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private IChartArea _priceArea;
	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (_indicators.TryGetValue(key, out var indicator))
			return indicator;

		indicator = create();
		_indicators.Add(key, indicator);
		if (_priceArea is { } area && key is "first" or "second" or "third")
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

}
