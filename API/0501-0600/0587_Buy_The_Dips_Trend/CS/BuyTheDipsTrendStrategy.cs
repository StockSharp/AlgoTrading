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

/// <summary>Trades fifty/two-hundred EMA crossings with full target reversals and actual percentage protection.</summary>
public class BuyTheDipsTrendStrategy : Strategy
{
	private readonly StrategyParam<int> _fastEmaPeriod;
	private readonly StrategyParam<int> _slowEmaPeriod;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _fast, _slow;
	private decimal? _previousFast, _previousSlow;

	/// <summary>Initializes the strategy parameters.</summary>
	public BuyTheDipsTrendStrategy()
	{
		_fastEmaPeriod = Param<int>(nameof(FastEmaPeriod), 50).SetDisplay(nameof(FastEmaPeriod), "Fast close EMA period.", "Parameters");
		_slowEmaPeriod = Param<int>(nameof(SlowEmaPeriod), 200).SetDisplay(nameof(SlowEmaPeriod), "Slower close EMA period.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 0.7m).SetDisplay(nameof(TakeProfitPercent), "Native actual-entry profit percentage; zero disables it.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 2m).SetDisplay(nameof(StopLossPercent), "Native actual-entry stop percentage; zero disables it.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Fast close EMA period.</summary>
	public int FastEmaPeriod
	{
		get => _fastEmaPeriod.Value;
		set => _fastEmaPeriod.Value = value;
	}

	/// <summary>Slower close EMA period.</summary>
	public int SlowEmaPeriod
	{
		get => _slowEmaPeriod.Value;
		set => _slowEmaPeriod.Value = value;
	}

	/// <summary>Native actual-entry profit percentage; zero disables it.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
	}

	/// <summary>Native actual-entry stop percentage; zero disables it.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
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
		_fast = _slow = null;
		_previousFast = _previousSlow = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaPeriod < 1 || SlowEmaPeriod <= FastEmaPeriod || TakeProfitPercent < 0m || StopLossPercent < 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_fast = new() { Length = FastEmaPeriod };
		_slow = new() { Length = SlowEmaPeriod };
		base.OnStarted2(time);
		StartProtection(TakeProfitPercent > 0m ? TakeProfitPercent.Percents() : new Unit(),
			StopLossPercent > 0m ? StopLossPercent.Percents() : new Unit(), useMarketOrders: true);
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
		var fast = Read(_fast, candle.ClosePrice, candle.OpenTime);
		var slow = Read(_slow, candle.ClosePrice, candle.OpenTime);
		var previousFast = _previousFast;
		var previousSlow = _previousSlow;
		_previousFast = fast;
		_previousSlow = slow;
		if (fast is not decimal f || slow is not decimal s || previousFast is not decimal oldFast || previousSlow is not decimal oldSlow || !CanTrade())
			return;

		if (oldFast <= oldSlow && f > s)
			MoveTo(Volume);
		else if (oldFast >= oldSlow && f < s)
			MoveTo(-Volume);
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
