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

/// <summary>Ichimoku Width Breakout strategy.</summary>
public class IchimokuWidthBreakoutStrategy : Strategy
{
	private readonly StrategyParam<int> _pTenkanPeriod;
	private readonly StrategyParam<int> _pKijunPeriod;
	private readonly StrategyParam<int> _pSenkouSpanBPeriod;
	private readonly StrategyParam<int> _pAvgPeriod;
	private readonly StrategyParam<decimal> _pMultiplier;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<decimal> _pStopLoss;
	private Ichimoku _cloud;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private readonly Queue<decimal> _samples = [];

	/// <summary>Initializes the strategy parameters.</summary>
	public IchimokuWidthBreakoutStrategy()
	{
		_pTenkanPeriod = Param(nameof(TenkanPeriod), 9)
			.SetGreaterThanZero()
			.SetDisplay("Tenkan Period", "Period for Tenkan-sen line", "Indicators")

			.SetOptimize(5, 20, 1);
		_pKijunPeriod = Param(nameof(KijunPeriod), 26)
			.SetGreaterThanZero()
			.SetDisplay("Kijun Period", "Period for Kijun-sen line", "Indicators")

			.SetOptimize(20, 40, 2);
		_pSenkouSpanBPeriod = Param(nameof(SenkouSpanBPeriod), 52)
			.SetGreaterThanZero()
			.SetDisplay("Senkou Span B Period", "Period for Senkou Span B line", "Indicators")

			.SetOptimize(40, 80, 4);
		_pAvgPeriod = Param(nameof(AvgPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Average Period", "Period for cloud width average calculation", "Indicators")

			.SetOptimize(10, 50, 5);
		_pMultiplier = Param(nameof(Multiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Multiplier", "Standard deviation multiplier for breakout detection", "Indicators")

			.SetOptimize(1.0m, 3.0m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pStopLoss = Param(nameof(StopLoss), 2.0m)
			.SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop Loss percentage", "Risk Management")

			.SetOptimize(1.0m, 5.0m, 0.5m);
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Tenkan Period.</summary>
	public int TenkanPeriod
	{
		get => _pTenkanPeriod.Value;
		set => _pTenkanPeriod.Value = value;
	}

	/// <summary>Kijun Period.</summary>
	public int KijunPeriod
	{
		get => _pKijunPeriod.Value;
		set => _pKijunPeriod.Value = value;
	}

	/// <summary>Senkou Span BPeriod.</summary>
	public int SenkouSpanBPeriod
	{
		get => _pSenkouSpanBPeriod.Value;
		set => _pSenkouSpanBPeriod.Value = value;
	}

	/// <summary>Avg Period.</summary>
	public int AvgPeriod
	{
		get => _pAvgPeriod.Value;
		set => _pAvgPeriod.Value = value;
	}

	/// <summary>Multiplier.</summary>
	public decimal Multiplier
	{
		get => _pMultiplier.Value;
		set => _pMultiplier.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Stop Loss.</summary>
	public decimal StopLoss
	{
		get => _pStopLoss.Value;
		set => _pStopLoss.Value = value;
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
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_cloud = new Ichimoku();
		_cloud.Tenkan.Length = TenkanPeriod;
		_cloud.Kijun.Length = KijunPeriod;
		_cloud.SenkouB.Length = SenkouSpanBPeriod;
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(2m, UnitTypes.Percent), new Unit(StopLoss, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
			Plot(area, _cloud);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var cloud = (IchimokuValue)_cloud.Process(candle);
		if (!_cloud.IsFormed || cloud.SenkouA is not decimal spanA || cloud.SenkouB is not decimal spanB)
			return;
		var cloudLow = Math.Min(spanA, spanB);
		var cloudHigh = Math.Max(spanA, spanB);
		var indicatorValue = Math.Abs(spanA - spanB);
		var value = indicatorValue;
		_samples.Enqueue(value);
		if (_samples.Count > AvgPeriod)
			_samples.Dequeue();
		if (_samples.Count < AvgPeriod)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var upper = mean + Multiplier * sd;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (value <= mean)
			{
				ApplyTarget(0m);
			}
			return;
		}
		if (sd <= 0m)
			return;
		var side = value > upper ? candle.ClosePrice > cloudHigh ? 1 : candle.ClosePrice < cloudLow ? -1 : 0 : 0;
		if (side == 0)
			return;
		ApplyTarget(side * Volume);
	}
}
