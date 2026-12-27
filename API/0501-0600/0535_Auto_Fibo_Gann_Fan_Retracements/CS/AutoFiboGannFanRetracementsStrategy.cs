namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Auto Fibo Gann Fan Retracements strategy.</summary>
public class AutoFiboGannFanRetracementsStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pChannelLength;
	private readonly Queue<(int index, decimal high, decimal low)> _bars = new();
	private (int index, decimal price)? _high, _low;
	private int _index;

	/// <summary>Current retracements between the latest observed swing extrema.</summary>
	public IReadOnlyList<decimal> FibonacciLevels { get; private set; } = [];

	/// <summary>Gann fan levels projected one observation ahead from the latest swing.</summary>
	public IReadOnlyList<decimal> GannLevels { get; private set; } = [];
	private DateTime _lastTime;

	/// <summary>Initializes the strategy parameters.</summary>
	public AutoFiboGannFanRetracementsStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pChannelLength = Param(nameof(ChannelLength), 20).SetGreaterThanZero()
			.SetDisplay("Channel Length", "Highest/Lowest lookback", "Indicators");
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Channel Length.</summary>
	public int ChannelLength
	{
		get => _pChannelLength.Value;
		set => _pChannelLength.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> Security is null ? [] : [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_bars.Clear();
		_high = _low = null;
		_index = -1;
		FibonacciLevels = [];
		GannLevels = [];
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (ChannelLength < 2)
			throw new InvalidOperationException("At least two observations are required to detect swing extrema.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_index++;
		_bars.Enqueue((_index, candle.HighPrice, candle.LowPrice));
		if (_bars.Count > ChannelLength)
			_bars.Dequeue();
		if (_bars.Count < ChannelLength)
			return;
		if (candle.HighPrice >= _bars.Max(bar => bar.high))
			_high = (_index, candle.HighPrice);
		if (candle.LowPrice <= _bars.Min(bar => bar.low))
			_low = (_index, candle.LowPrice);
		if (_high is not { } high || _low is not { } low || high.index == low.index)
			return;
		var first = high.index < low.index ? high : low;
		var last = high.index > low.index ? high : low;
		var range = last.price - first.price;
		FibonacciLevels = new[] { 0m, .236m, .382m, .5m, .618m, .786m, 1m }.Select(ratio => last.price - range * ratio).ToArray();
		var slope = range / (last.index - first.index);
		GannLevels = new[] { .125m, .25m, 1m / 3m, .5m, 1m, 2m, 3m, 4m, 8m }.Select(ratio => last.price + slope * ratio * (_index - last.index + 1)).ToArray();
		LogInfo("Fibonacci: {0}; Gann: {1}", string.Join(", ", FibonacciLevels), string.Join(", ", GannLevels));
	}

}
