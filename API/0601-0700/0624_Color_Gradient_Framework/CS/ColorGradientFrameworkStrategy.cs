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

/// <summary>Color Gradient Framework Strategy</summary>
public class ColorGradientFrameworkStrategy : Strategy
{
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private RelativeStrengthIndex _rsi;
	private decimal? _previousRsi;

	/// <summary>ARGB red-to-green color of the last formed RSI.</summary>
	public uint? GradientColor { get; private set; }

	/// <summary>Initializes the strategy parameters.</summary>
	public ColorGradientFrameworkStrategy()
	{
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "Wilder RSI length.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Wilder RSI length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_rsi = null; _previousRsi = null; GradientColor = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || RsiLength < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_rsi = new() { Length = RsiLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(CreateChartArea(), _rsi);
		}
	}

	private void Plot(IChartArea area, IIndicator indicator)
	{
		var element = DrawIndicator(area, indicator);
		indicator.Changed += (_, value) =>
		{
			var data = area.Chart.CreateData();
			data.Group(value.Time).Add(element, value);
			area.Chart.Draw(data);
		};
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var rsi = Read(_rsi, candle.ClosePrice, candle.OpenTime); var prior = _previousRsi; _previousRsi = rsi;
		if (rsi is not decimal value) return; GradientColor = CalculateGradient(value);
		if (!CanTrade() || prior is not decimal previous) return;
		if (previous <= 50m && value > 50m) MoveTo(Volume);
		else if (previous >= 50m && value < 50m) MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed ? result.GetValue<decimal>() : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	/// <summary>Maps RSI in [0,100] to an opaque red-to-green ARGB value.</summary>
	public uint CalculateGradient(decimal rsi)
	{
		if (rsi < 0m || rsi > 100m) throw new ArgumentOutOfRangeException(nameof(rsi));
		var green = (uint)(255m * rsi / 100m);
		return 0xFF000000u | ((255u - green) << 16) | (green << 8);
	}

}
