namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Charting;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Dynamic Dots Dashboard trading rules.</summary>
public class DynamicDotsDashboardStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _tenkanLength;
	private readonly StrategyParam<int> _kijunLength;
	private readonly StrategyParam<int> _senkouLength;
	private readonly StrategyParam<int> _displacement;
	private readonly StrategyParam<int> _zeroLagFastLength;
	private readonly StrategyParam<int> _zeroLagSlowLength;
	private IChartLineElement _scoreLine;
	private DateTime _lastTime;
	private Order _pending;
	/// <summary>Latest signed majority of cloud and zero-lag votes.</summary>
	public int DashboardScore { get; private set; }

	/// <summary>Initializes the strategy parameters.</summary>
	public DynamicDotsDashboardStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_tenkanLength = Param<int>(nameof(TenkanLength), 9).SetDisplay(nameof(TenkanLength), "TenkanLength calculation length.", "Parameters");
		_kijunLength = Param<int>(nameof(KijunLength), 26).SetDisplay(nameof(KijunLength), "KijunLength calculation length.", "Parameters");
		_senkouLength = Param<int>(nameof(SenkouLength), 52).SetDisplay(nameof(SenkouLength), "SenkouLength calculation length.", "Parameters");
		_displacement = Param<int>(nameof(Displacement), 26).SetDisplay(nameof(Displacement), "Displacement calculation length.", "Parameters");
		_zeroLagFastLength = Param<int>(nameof(ZeroLagFastLength), 10).SetDisplay(nameof(ZeroLagFastLength), "ZeroLagFastLength calculation length.", "Parameters");
		_zeroLagSlowLength = Param<int>(nameof(ZeroLagSlowLength), 30).SetDisplay(nameof(ZeroLagSlowLength), "ZeroLagSlowLength calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>TenkanLength calculation length.</summary>
	public int TenkanLength
	{
		get => _tenkanLength.Value;
		set => _tenkanLength.Value = value;
	}

	/// <summary>KijunLength calculation length.</summary>
	public int KijunLength
	{
		get => _kijunLength.Value;
		set => _kijunLength.Value = value;
	}

	/// <summary>SenkouLength calculation length.</summary>
	public int SenkouLength
	{
		get => _senkouLength.Value;
		set => _senkouLength.Value = value;
	}

	/// <summary>Displacement calculation length.</summary>
	public int Displacement
	{
		get => _displacement.Value;
		set => _displacement.Value = value;
	}

	/// <summary>ZeroLagFastLength calculation length.</summary>
	public int ZeroLagFastLength
	{
		get => _zeroLagFastLength.Value;
		set => _zeroLagFastLength.Value = value;
	}

	/// <summary>ZeroLagSlowLength calculation length.</summary>
	public int ZeroLagSlowLength
	{
		get => _zeroLagSlowLength.Value;
		set => _zeroLagSlowLength.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_scoreLine = null;
		_lastTime = default;
		_pending = null;
		DashboardScore = 0;
		_indicators.Clear();
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || TenkanLength < 1 || KijunLength < 1 || SenkouLength < 1 || Displacement < 0 || ZeroLagFastLength < 1 || ZeroLagSlowLength < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			_scoreLine = GetChart().CreateLineElement();
			GetChart().AddElement(CreateChartArea(), _scoreLine);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var length = Math.Max(TenkanLength, Math.Max(KijunLength, SenkouLength)); var highs = Window("high", candle.HighPrice, length); var lows = Window("low", candle.LowPrice, length);
		var lag1 = (ZeroLagFastLength - 1) / 2; var lag2 = (ZeroLagSlowLength - 1) / 2; var prices = Window("lag", candle.ClosePrice, Math.Max(lag1, lag2) + 1);
		var first = prices.Count > lag1 ? Ema("zero1", ZeroLagFastLength, 2m * candle.ClosePrice - prices[prices.Count - 1 - lag1], candle.OpenTime) : null;
		var second = prices.Count > lag2 ? Ema("zero2", ZeroLagSlowLength, 2m * candle.ClosePrice - prices[prices.Count - 1 - lag2], candle.OpenTime) : null;
		if (highs.Count < length) return;
		decimal Mid(int n) => (highs.TakeLast(n).Max() + lows.TakeLast(n).Min()) / 2m;
		var a = Window("spanA", (Mid(TenkanLength) + Mid(KijunLength)) / 2m, Displacement + 1); var b = Window("spanB", Mid(SenkouLength), Displacement + 1);
		if (first is null || second is null || a.Count < Displacement + 1) return;
		var cloud = candle.ClosePrice > Math.Max(a[0], b[0]) ? 1 : candle.ClosePrice < Math.Min(a[0], b[0]) ? -1 : 0;
		DashboardScore = cloud + Math.Sign(candle.ClosePrice - first.Value) + Math.Sign(candle.ClosePrice - second.Value);
		if (_scoreLine is not null)
		{
			var chart = GetChart(); var data = chart.CreateData(); data.Group(candle.OpenTime).Add(_scoreLine, DashboardScore, double.NaN); chart.Draw(data);
		}
		if (!CanTrade()) return;
		if (DashboardScore > 0 && Position <= 0m) MoveTo(Volume);
		else if (DashboardScore < 0 && Position >= 0m) MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>(null) : null;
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

	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (!_indicators.TryGetValue(key, out var indicator)) _indicators.Add(key, indicator = create());
		return indicator;
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

}
