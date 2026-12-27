namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Dual Phase Trend Regime trading rules.</summary>
public class DualPhaseTrendRegimeStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _volatilityPeriod;
	private readonly StrategyParam<int> _currentPeriod;
	private readonly StrategyParam<int> _refitInterval;
	private readonly StrategyParam<int> _smoothing;
	private readonly StrategyParam<int> _fastLength;
	private readonly StrategyParam<int> _slowLength;
	private readonly StrategyParam<string> _signalSource;
	private readonly StrategyParam<string> _tradeDirection;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousClose;
	private decimal? _previousDifference;
	private decimal? _threshold;
	private int _refit;
	private bool? _highRegime;

	/// <summary>Initializes the strategy parameters.</summary>
	public DualPhaseTrendRegimeStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_volatilityPeriod = Param<int>(nameof(VolatilityPeriod), 20).SetDisplay(nameof(VolatilityPeriod), "VolatilityPeriod calculation length.", "Parameters");
		_currentPeriod = Param<int>(nameof(CurrentPeriod), 50).SetDisplay(nameof(CurrentPeriod), "CurrentPeriod calculation length.", "Parameters");
		_refitInterval = Param<int>(nameof(RefitInterval), 10).SetDisplay(nameof(RefitInterval), "RefitInterval calculation length.", "Parameters");
		_smoothing = Param<int>(nameof(Smoothing), 5).SetDisplay(nameof(Smoothing), "Smoothing calculation length.", "Parameters");
		_fastLength = Param<int>(nameof(FastLength), 10).SetDisplay(nameof(FastLength), "FastLength calculation length.", "Parameters");
		_slowLength = Param<int>(nameof(SlowLength), 30).SetDisplay(nameof(SlowLength), "SlowLength calculation length.", "Parameters");
		_signalSource = Param<string>(nameof(SignalSource), "Both").SetDisplay(nameof(SignalSource), "SignalSource selection.", "Parameters");
		_tradeDirection = Param<string>(nameof(TradeDirection), "Both").SetDisplay(nameof(TradeDirection), "TradeDirection selection.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>VolatilityPeriod calculation length.</summary>
	public int VolatilityPeriod
	{
		get => _volatilityPeriod.Value;
		set => _volatilityPeriod.Value = value;
	}

	/// <summary>CurrentPeriod calculation length.</summary>
	public int CurrentPeriod
	{
		get => _currentPeriod.Value;
		set => _currentPeriod.Value = value;
	}

	/// <summary>RefitInterval calculation length.</summary>
	public int RefitInterval
	{
		get => _refitInterval.Value;
		set => _refitInterval.Value = value;
	}

	/// <summary>Smoothing calculation length.</summary>
	public int Smoothing
	{
		get => _smoothing.Value;
		set => _smoothing.Value = value;
	}

	/// <summary>FastLength calculation length.</summary>
	public int FastLength
	{
		get => _fastLength.Value;
		set => _fastLength.Value = value;
	}

	/// <summary>SlowLength calculation length.</summary>
	public int SlowLength
	{
		get => _slowLength.Value;
		set => _slowLength.Value = value;
	}

	/// <summary>SignalSource selection.</summary>
	public string SignalSource
	{
		get => _signalSource.Value;
		set => _signalSource.Value = value;
	}

	/// <summary>TradeDirection selection.</summary>
	public string TradeDirection
	{
		get => _tradeDirection.Value;
		set => _tradeDirection.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousClose = _previousDifference = _threshold = null; _refit = 0; _highRegime = null;
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || VolatilityPeriod < 2 || CurrentPeriod < 2 || RefitInterval < 1 || Smoothing < 1 || FastLength < 2 || SlowLength < 2 || SignalSource is not ("Both" or "Regime" or "Oscillator") || TradeDirection is not ("Both" or "Long" or "Short"))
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
		var fastPrices = Window("fast", candle.ClosePrice, FastLength); var slowPrices = Window("slow", candle.ClosePrice, SlowLength); var oldClose = _previousClose; _previousClose = candle.ClosePrice;
		if (oldClose is not > 0m) return;
		var returns = Window("returns", candle.ClosePrice / oldClose.Value - 1m, VolatilityPeriod); if (returns.Count < VolatilityPeriod) return;
		var volatility = Mean("smooth", Smoothing, Sd(returns)); if (volatility is null) return;
		var history = Window("fit", volatility.Value, CurrentPeriod); if (history.Count < CurrentPeriod || fastPrices.Count < FastLength || slowPrices.Count < SlowLength) return;
		if (_threshold is null || _refit++ >= RefitInterval) { _threshold = history.Average(); _refit = 0; }
		var high = volatility > _threshold; var fast = Slope(fastPrices); var slow = Slope(slowPrices); var difference = fast - slow;
		var regimeSignal = _highRegime is bool beforeRegime && high != beforeRegime ? Math.Sign(high ? fast : slow) : 0;
		var crossSignal = _previousDifference <= 0m && difference > 0m ? 1 : _previousDifference >= 0m && difference < 0m ? -1 : 0;
		_highRegime = high; _previousDifference = difference;
		var direction = SignalSource == "Regime" ? regimeSignal : SignalSource == "Oscillator" ? crossSignal : regimeSignal != 0 ? regimeSignal : crossSignal;
		if (!CanTrade()) return;
		if (direction > 0 && TradeDirection != "Short" && Position <= 0m) MoveTo(Volume);
		else if (direction < 0 && TradeDirection != "Long" && Position >= 0m) MoveTo(-Volume);
		else if (Position != 0m && direction * Position < 0m) MoveTo(0m);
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

	private decimal? Mean(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Average();
	}

	private static decimal Sd(IReadOnlyList<decimal> values)
	{
		var mean = values.Average();
		return (decimal)Math.Sqrt((double)(values.Sum(v => (v - mean) * (v - mean)) / values.Count));
	}

	private static decimal Slope(IReadOnlyList<decimal> values)
	{
		var n = values.Count; var center = (n - 1m) / 2m; var mean = values.Average();
		var numerator = values.Select((v, i) => (i - center) * (v - mean)).Sum();
		return numerator / (n * (n * n - 1m) / 12m);
	}

}
