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

/// <summary>Adx Slope Breakout strategy.</summary>
public class AdxSlopeBreakoutStrategy : Strategy
{
	private readonly StrategyParam<int> _pAdxPeriod;
	private readonly StrategyParam<int> _pSlopePeriod;
	private readonly StrategyParam<decimal> _pBreakoutMultiplier;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pMinAdx;
	private readonly StrategyParam<DataType> _pCandleType;
	private AverageDirectionalIndex _adx;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private readonly Queue<decimal> _samples = [];
	private int _cooldown;
	private decimal? _previousValue;

	/// <summary>Initializes the strategy parameters.</summary>
	public AdxSlopeBreakoutStrategy()
	{
		_pAdxPeriod = Param(nameof(AdxPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("ADX Period", "Period for ADX calculation", "Indicator Parameters")
			.SetOptimize(10, 20, 2);
		_pSlopePeriod = Param(nameof(SlopePeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Slope Period", "Period for slope statistics calculation", "Strategy Parameters")
			.SetOptimize(10, 50, 5);
		_pBreakoutMultiplier = Param(nameof(BreakoutMultiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Breakout Multiplier", "Standard deviation multiplier for breakout detection", "Strategy Parameters")
			.SetOptimize(1.5m, 4m, 0.5m);
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk Management");
		_pCooldownBars = Param(nameof(CooldownBars), 1200)
			.SetRange(1, 5000)
			.SetDisplay("Cooldown Bars", "Bars to wait between orders", "Risk Management");
		_pMinAdx = Param(nameof(MinAdx), 25m)
			.SetGreaterThanZero()
			.SetDisplay("Min ADX", "Minimum ADX level required for entries", "Signal Filters");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Adx Period.</summary>
	public int AdxPeriod
	{
		get => _pAdxPeriod.Value;
		set => _pAdxPeriod.Value = value;
	}

	/// <summary>Slope Period.</summary>
	public int SlopePeriod
	{
		get => _pSlopePeriod.Value;
		set => _pSlopePeriod.Value = value;
	}

	/// <summary>Breakout Multiplier.</summary>
	public decimal BreakoutMultiplier
	{
		get => _pBreakoutMultiplier.Value;
		set => _pBreakoutMultiplier.Value = value;
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Min Adx.</summary>
	public decimal MinAdx
	{
		get => _pMinAdx.Value;
		set => _pMinAdx.Value = value;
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
		_lastTime = default;
		_pendingOrder = null;
		_samples.Clear();
		_cooldown = default;
		_previousValue = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_adx = new AverageDirectionalIndex { Length = AdxPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(0m, UnitTypes.Absolute), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
		foreach (var field in new[] { Level1Fields.BestBidPrice, Level1Fields.BestAskPrice })
		{
			var quote = new Subscription(DataType.Level1, Security);
			quote.MarketData.BuildField = field;
			SubscribeLevel1(quote).Start();
		}
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(CreateChartArea(), _adx);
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
		var adx = (AverageDirectionalIndexValue)_adx.Process(candle);
		if (!_adx.IsFormed || adx.MovingAverage is not decimal indicatorValue || adx.Dx.Plus is not decimal plus || adx.Dx.Minus is not decimal minus)
			return;
		var previous = _previousValue;
		_previousValue = indicatorValue;
		if (previous is null)
			return;
		var value = indicatorValue - previous.Value;
		_samples.Enqueue(value);
		if (_samples.Count > SlopePeriod)
			_samples.Dequeue();
		if (_samples.Count < SlopePeriod)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var lower = mean - BreakoutMultiplier * sd;
		var upper = mean + BreakoutMultiplier * sd;
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (value <= mean || (Position > 0m ? plus <= minus : plus >= minus))
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
			return;
		}
		if (cooling || sd <= 0m)
			return;
		var side = value > upper && indicatorValue >= MinAdx ? plus > minus ? 1 : plus < minus ? -1 : 0 : 0;
		if (side == 0)
			return;
		ApplyTarget(side * Volume);
		_cooldown = CooldownBars;
	}
}
