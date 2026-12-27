namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Donchian Zig Zag LuxAlgo trading rules.</summary>
public class DonchianZigZagLuxAlgoStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _donchianLength;
	private readonly StrategyParam<int> _bounceSpeed;
	private DateTime _lastTime;
	private Order _pending;
	private int _touch;
	private int _bounce;
	private decimal? _previousClose;
	private decimal? _zigzag;

	/// <summary>Initializes the strategy parameters.</summary>
	public DonchianZigZagLuxAlgoStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_donchianLength = Param<int>(nameof(DonchianLength), 20).SetDisplay(nameof(DonchianLength), "DonchianLength calculation length.", "Parameters");
		_bounceSpeed = Param<int>(nameof(BounceSpeed), 3).SetDisplay(nameof(BounceSpeed), "BounceSpeed calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>DonchianLength calculation length.</summary>
	public int DonchianLength
	{
		get => _donchianLength.Value;
		set => _donchianLength.Value = value;
	}

	/// <summary>BounceSpeed calculation length.</summary>
	public int BounceSpeed
	{
		get => _bounceSpeed.Value;
		set => _bounceSpeed.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_touch = _bounce = 0; _previousClose = _zigzag = null;
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || DonchianLength < 2 || BounceSpeed < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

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
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var highs = Window("high", candle.HighPrice, DonchianLength + 1); var lows = Window("low", candle.LowPrice, DonchianLength + 1);
		var priorClose = _previousClose; _previousClose = candle.ClosePrice;
		if (highs.Count < DonchianLength + 1) return;
		var upper = highs.Take(DonchianLength).Max(); var lower = lows.Take(DonchianLength).Min(); var direction = 0;
		if (candle.LowPrice <= lower) { _touch = 1; _bounce = 0; _zigzag = candle.LowPrice; }
		else if (candle.HighPrice >= upper) { _touch = -1; _bounce = 0; _zigzag = candle.HighPrice; }
		else if (_touch != 0 && priorClose is decimal old)
		{
			if ((candle.ClosePrice - old) * _touch > 0m) _bounce++; else _bounce = 0;
			if (_bounce >= BounceSpeed && (candle.ClosePrice - _zigzag.Value) * _touch > 0m) { direction = _touch; _touch = _bounce = 0; }
		}
		if (!CanTrade()) return;
		if (direction > 0 && Position <= 0m) MoveTo(Volume);
		else if (direction < 0 && Position >= 0m) MoveTo(-Volume);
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

}
