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

/// <summary>CANX MA Crossover Strategy</summary>
public class CanxMaCrossoverStrategy : Strategy
{
	private readonly StrategyParam<int> _fastEmaPeriod;
	private readonly StrategyParam<int> _multiplier;
	private readonly StrategyParam<bool> _isLongOnly;
	private readonly StrategyParam<int> _startYear;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _fast, _slow;
	private decimal? _previousFast, _previousSlow;

	/// <summary>Initializes the strategy parameters.</summary>
	public CanxMaCrossoverStrategy()
	{
		_fastEmaPeriod = Param<int>(nameof(FastEmaPeriod), 12).SetDisplay(nameof(FastEmaPeriod), "Fast HL2 EMA.", "Parameters");
		_multiplier = Param<int>(nameof(Multiplier), 3).SetDisplay(nameof(Multiplier), "Slow EMA length is fast length times this integer.", "Parameters");
		_isLongOnly = Param<bool>(nameof(IsLongOnly), true).SetDisplay(nameof(IsLongOnly), "Close longs on a bearish crossing without opening shorts.", "Parameters");
		_startYear = Param<int>(nameof(StartYear), 2000).SetDisplay(nameof(StartYear), "First UTC year allowing new exposure.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Fast HL2 EMA.</summary>
	public int FastEmaPeriod
	{
		get => _fastEmaPeriod.Value;
		set => _fastEmaPeriod.Value = value;
	}

	/// <summary>Slow EMA length is fast length times this integer.</summary>
	public int Multiplier
	{
		get => _multiplier.Value;
		set => _multiplier.Value = value;
	}

	/// <summary>Close longs on a bearish crossing without opening shorts.</summary>
	public bool IsLongOnly
	{
		get => _isLongOnly.Value;
		set => _isLongOnly.Value = value;
	}

	/// <summary>First UTC year allowing new exposure.</summary>
	public int StartYear
	{
		get => _startYear.Value;
		set => _startYear.Value = value;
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
		_fast = _slow = null; _previousFast = _previousSlow = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaPeriod < 1 || Multiplier < 2 || (long)FastEmaPeriod * Multiplier > int.MaxValue || StartYear < 1 || StartYear > 9999)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_fast = new() { Length = FastEmaPeriod }; _slow = new() { Length = FastEmaPeriod * Multiplier };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _fast);
			Plot(area, _slow);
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
		var median = (candle.HighPrice + candle.LowPrice) / 2m;
		var fast = Read(_fast, median, candle.OpenTime); var slow = Read(_slow, median, candle.OpenTime);
		var previousFast = _previousFast; var previousSlow = _previousSlow; _previousFast = fast; _previousSlow = slow;
		if (!CanTrade() || candle.OpenTime.Year < StartYear || fast is not decimal f || slow is not decimal l
			|| previousFast is not decimal pf || previousSlow is not decimal pl) return;
		if (pf <= pl && f > l) MoveTo(Volume);
		else if (pf >= pl && f < l) MoveTo(IsLongOnly ? 0m : -Volume);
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

}
