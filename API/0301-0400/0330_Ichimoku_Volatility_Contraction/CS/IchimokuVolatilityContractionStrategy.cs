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

/// <summary>Ichimoku Volatility Contraction strategy.</summary>
public class IchimokuVolatilityContractionStrategy : Strategy
{
	private readonly StrategyParam<int> _pTenkanPeriod;
	private readonly StrategyParam<int> _pKijunPeriod;
	private readonly StrategyParam<int> _pSenkouSpanBPeriod;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<decimal> _pDeviationFactor;
	private readonly StrategyParam<DataType> _pCandleType;
	private Ichimoku _cloud;
	private AverageTrueRange _atr;
	private SimpleMovingAverage _mean;
	private StandardDeviation _sd;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public IchimokuVolatilityContractionStrategy()
	{
		_pTenkanPeriod = Param(nameof(TenkanPeriod), 9)
			.SetGreaterThanZero()
			.SetDisplay("Tenkan Period", "Period for Tenkan-sen (Conversion Line)", "Ichimoku Settings")

			.SetOptimize(7, 11, 1);
		_pKijunPeriod = Param(nameof(KijunPeriod), 26)
			.SetGreaterThanZero()
			.SetDisplay("Kijun Period", "Period for Kijun-sen (Base Line)", "Ichimoku Settings")

			.SetOptimize(20, 30, 2);
		_pSenkouSpanBPeriod = Param(nameof(SenkouSpanBPeriod), 52)
			.SetGreaterThanZero()
			.SetDisplay("Senkou Span B Period", "Period for Senkou Span B (Leading Span B)", "Ichimoku Settings")

			.SetOptimize(40, 60, 4);
		_pAtrPeriod = Param(nameof(AtrPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("ATR Period", "Period for Average True Range calculation", "Volatility Settings")

			.SetOptimize(10, 20, 2);
		_pDeviationFactor = Param(nameof(DeviationFactor), 2.0m)
			.SetGreaterThanZero()
			.SetDisplay("Deviation Factor", "Factor multiplied by standard deviation to detect volatility contraction", "Volatility Settings")

			.SetOptimize(1.5m, 3.0m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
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

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Deviation Factor.</summary>
	public decimal DeviationFactor
	{
		get => _pDeviationFactor.Value;
		set => _pDeviationFactor.Value = value;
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
		_atr = new AverageTrueRange { Length = AtrPeriod };
		_mean = new SimpleMovingAverage { Length = AtrPeriod };
		_sd = new StandardDeviation { Length = AtrPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(2m, UnitTypes.Percent), new Unit(1m, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
		foreach (var field in new[] { Level1Fields.BestBidPrice, Level1Fields.BestAskPrice })
		{
			var quotes = new Subscription(DataType.Level1, Security);
			quotes.MarketData.BuildField = field;
			SubscribeLevel1(quotes).Start();
		}
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _cloud);
			Plot(CreateChartArea(), _atr);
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
		var cloud = (IchimokuValue)_cloud.Process(candle);
		var atr = CandleValue(_atr, candle);
		if (!_atr.IsFormed)
			return;
		var mean = NumberValue(_mean, atr, candle.OpenTime);
		var sd = NumberValue(_sd, atr, candle.OpenTime);
		if (!_cloud.IsFormed || !_mean.IsFormed || !_sd.IsFormed || cloud.Kijun is not decimal kijun
			|| cloud.Tenkan is not decimal tenkan || cloud.SenkouA is not decimal a || cloud.SenkouB is not decimal b)
			return;
		var contraction = atr <= mean - DeviationFactor * sd;
		TradeSignals(contraction && candle.ClosePrice > Math.Max(a, b) && tenkan > kijun,
			contraction && candle.ClosePrice < Math.Min(a, b) && tenkan < kijun,
			candle.ClosePrice < Math.Min(a, b) || candle.ClosePrice < kijun,
			candle.ClosePrice > Math.Max(a, b) || candle.ClosePrice > kijun);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (side != 0 && Math.Sign(Position) != side)
			ApplyTarget(side * Volume);
		else if (Position > 0m && closeLong || Position < 0m && closeShort)
			ApplyTarget(0m);
	}

}
