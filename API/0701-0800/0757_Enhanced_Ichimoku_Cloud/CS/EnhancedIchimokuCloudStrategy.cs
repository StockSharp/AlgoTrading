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

/// <summary>Enhanced Ichimoku Cloud strategy.</summary>
public class EnhancedIchimokuCloudStrategy : Strategy
{
	private readonly StrategyParam<int> _pConversionPeriods;
	private readonly StrategyParam<int> _pBasePeriods;
	private readonly StrategyParam<int> _pLaggingSpan2Periods;
	private readonly StrategyParam<int> _pDisplacement;
	private readonly StrategyParam<int> _pEmaPeriod;
	private readonly StrategyParam<int> _pBreakoutLookback;
	private readonly StrategyParam<DateTime> _pStartDate;
	private readonly StrategyParam<DateTime> _pEndDate;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _ema;
	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;

	/// <summary>Initializes the strategy parameters.</summary>
	public EnhancedIchimokuCloudStrategy()
	{
		_pConversionPeriods = Param(nameof(ConversionPeriods), 7).SetGreaterThanZero()
			.SetDisplay("Conversion Periods", "Conversion Periods", "Strategy");
		_pBasePeriods = Param(nameof(BasePeriods), 211).SetGreaterThanZero()
			.SetDisplay("Base Periods", "Base Periods", "Strategy");
		_pLaggingSpan2Periods = Param(nameof(LaggingSpan2Periods), 120).SetGreaterThanZero()
			.SetDisplay("Lagging Span2Periods", "Lagging Span2Periods", "Strategy");
		_pDisplacement = Param(nameof(Displacement), 41)
			.SetDisplay("Displacement", "Displacement", "Strategy");
		_pEmaPeriod = Param(nameof(EmaPeriod), 171).SetGreaterThanZero()
			.SetDisplay("Ema Period", "Ema Period", "Strategy");
		_pBreakoutLookback = Param(nameof(BreakoutLookback), 25).SetGreaterThanZero()
			.SetDisplay("Breakout Lookback", "Breakout Lookback", "Strategy");
		_pStartDate = Param(nameof(StartDate), new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc))
			.SetDisplay("Start Date", "Start Date", "Strategy");
		_pEndDate = Param(nameof(EndDate), new DateTime(2069, 12, 31, 0, 0, 0, DateTimeKind.Utc))
			.SetDisplay("End Date", "End Date", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame())
			.SetDisplay("Candle Type", "Candle Type", "Strategy");
	}

	/// <summary>Conversion Periods.</summary>
	public int ConversionPeriods
	{
		get => _pConversionPeriods.Value;
		set => _pConversionPeriods.Value = value;
	}

	/// <summary>Base Periods.</summary>
	public int BasePeriods
	{
		get => _pBasePeriods.Value;
		set => _pBasePeriods.Value = value;
	}

	/// <summary>Lagging Span2Periods.</summary>
	public int LaggingSpan2Periods
	{
		get => _pLaggingSpan2Periods.Value;
		set => _pLaggingSpan2Periods.Value = value;
	}

	/// <summary>Displacement.</summary>
	public int Displacement
	{
		get => _pDisplacement.Value;
		set => _pDisplacement.Value = value;
	}

	/// <summary>Ema Period.</summary>
	public int EmaPeriod
	{
		get => _pEmaPeriod.Value;
		set => _pEmaPeriod.Value = value;
	}

	/// <summary>Breakout Lookback.</summary>
	public int BreakoutLookback
	{
		get => _pBreakoutLookback.Value;
		set => _pBreakoutLookback.Value = value;
	}

	/// <summary>Start Date.</summary>
	public DateTime StartDate
	{
		get => _pStartDate.Value;
		set => _pStartDate.Value = value;
	}

	/// <summary>End Date.</summary>
	public DateTime EndDate
	{
		get => _pEndDate.Value;
		set => _pEndDate.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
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
		_bars.Clear();
		_lastTime = default;
		_pendingOrder = null;
		_capacity = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		if (StartDate.Kind != DateTimeKind.Utc || EndDate.Kind != DateTimeKind.Utc || StartDate >= EndDate)
			throw new InvalidOperationException("A positive UTC date window is required.");
		base.OnStarted2(time);
		ResetState();
		_capacity = Math.Max(8, new[] { ConversionPeriods, BasePeriods, LaggingSpan2Periods, Displacement, EmaPeriod, BreakoutLookback }.Max() * 3 + 8);
		_ema = new ExponentialMovingAverage { Length = EmaPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _ema);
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

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading()
		&& (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

	private void ApplyTarget(decimal target)
	{
		var delta = target - Position;
		if (delta > 0m)
			_pendingOrder = BuyMarket(delta);
		else if (delta < 0m)
			_pendingOrder = SellMarket(-delta);
	}

	private static decimal CandleValue(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(candle);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private static decimal NumberValue(IIndicator indicator, decimal number, DateTime time)
	{
		var value = indicator.Process(number, time, true);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_bars.Add(candle);
		if (_bars.Count > _capacity)
			_bars.RemoveAt(0);
		var ema = CandleValue(_ema, candle);
		var last = _bars.Count - 1;
		var warmup = Math.Max(Math.Max(ConversionPeriods, BasePeriods), LaggingSpan2Periods) + Displacement;
		if (_bars.Count < warmup || !_ema.IsFormed || last < BreakoutLookback || !CanTrade)
			return;
		decimal Mid(int end, int length)
		{
			var sample = _bars.Skip(end - length + 1).Take(length).ToArray();
			return (sample.Max(b => b.HighPrice) + sample.Min(b => b.LowPrice)) / 2m;
		}
		var tenkan = Mid(last, ConversionPeriods);
		var kijun = Mid(last, BasePeriods);
		var shifted = last - Displacement;
		var spanA = (Mid(shifted, ConversionPeriods) + Mid(shifted, BasePeriods)) / 2m;
		var spanB = Mid(shifted, LaggingSpan2Periods);
		var active = candle.OpenTime >= StartDate && candle.OpenTime <= EndDate;
		if (Position > 0m && (!active || tenkan < kijun))
			ApplyTarget(0m);
		else if (Position == 0m && active && spanA > spanB && candle.ClosePrice > _bars[last - BreakoutLookback].HighPrice && tenkan > kijun && candle.ClosePrice > ema)
			ApplyTarget(Volume);
	}
}
