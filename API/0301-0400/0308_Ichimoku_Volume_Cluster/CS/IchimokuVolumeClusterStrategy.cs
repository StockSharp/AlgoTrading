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

/// <summary>Ichimoku Volume Cluster strategy.</summary>
public class IchimokuVolumeClusterStrategy : Strategy
{
	private readonly StrategyParam<int> _pTenkanPeriod;
	private readonly StrategyParam<int> _pKijunPeriod;
	private readonly StrategyParam<int> _pSenkouSpanBPeriod;
	private readonly StrategyParam<int> _pVolumeAvgPeriod;
	private readonly StrategyParam<decimal> _pVolumeStdDevMultiplier;
	private readonly StrategyParam<DataType> _pCandleType;
	private Ichimoku _cloud;
	private SimpleMovingAverage _volumeMean;
	private StandardDeviation _volumeDeviation;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public IchimokuVolumeClusterStrategy()
	{
		_pTenkanPeriod = Param(nameof(TenkanPeriod), 9)
			.SetGreaterThanZero()
			.SetDisplay("Tenkan-sen Period", "Period for Tenkan-sen (Conversion Line)", "Ichimoku Settings")

			.SetOptimize(7, 12, 1);
		_pKijunPeriod = Param(nameof(KijunPeriod), 26)
			.SetGreaterThanZero()
			.SetDisplay("Kijun-sen Period", "Period for Kijun-sen (Base Line)", "Ichimoku Settings")

			.SetOptimize(20, 30, 2);
		_pSenkouSpanBPeriod = Param(nameof(SenkouSpanBPeriod), 52)
			.SetGreaterThanZero()
			.SetDisplay("Senkou Span B Period", "Period for Senkou Span B (Leading Span B)", "Ichimoku Settings")

			.SetOptimize(40, 60, 4);
		_pVolumeAvgPeriod = Param(nameof(VolumeAvgPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Volume Average Period", "Period for volume average and standard deviation", "Volume Settings")

			.SetOptimize(10, 30, 5);
		_pVolumeStdDevMultiplier = Param(nameof(VolumeStdDevMultiplier), 2.0m)
			.SetGreaterThanZero()
			.SetDisplay("Volume StdDev Multiplier", "Standard deviation multiplier for volume threshold", "Volume Settings")

			.SetOptimize(1.0m, 3.0m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromHours(1).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles for strategy", "General");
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

	/// <summary>Volume Avg Period.</summary>
	public int VolumeAvgPeriod
	{
		get => _pVolumeAvgPeriod.Value;
		set => _pVolumeAvgPeriod.Value = value;
	}

	/// <summary>Volume Std Dev Multiplier.</summary>
	public decimal VolumeStdDevMultiplier
	{
		get => _pVolumeStdDevMultiplier.Value;
		set => _pVolumeStdDevMultiplier.Value = value;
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
		_volumeMean = new SimpleMovingAverage { Length = VolumeAvgPeriod };
		_volumeDeviation = new StandardDeviation { Length = VolumeAvgPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _cloud);
			Plot(CreateChartArea(), _volumeMean);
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
		var result = (IchimokuValue)_cloud.Process(candle);
		var mean = NumberValue(_volumeMean, candle.TotalVolume, candle.OpenTime);
		var deviation = NumberValue(_volumeDeviation, candle.TotalVolume, candle.OpenTime);
		if (!_cloud.IsFormed || !_volumeMean.IsFormed || !_volumeDeviation.IsFormed
			|| result.Tenkan is not decimal tenkan || result.Kijun is not decimal kijun
			|| result.SenkouA is not decimal spanA || result.SenkouB is not decimal spanB || !CanTrade)
			return;
		var price = candle.ClosePrice;
		var low = Math.Min(spanA, spanB);
		var high = Math.Max(spanA, spanB);
		var spike = candle.TotalVolume > mean + VolumeStdDevMultiplier * deviation;
		var side = spike && price > high && tenkan > kijun ? 1 : spike && price < low && tenkan < kijun ? -1 : 0;
		if (side != 0 && Math.Sign(Position) != side)
			ApplyTarget(side * Volume);
		else if (Position > 0m ? price < low || price < kijun : Position < 0m && (price > high || price > kijun))
			ApplyTarget(0m);
	}

}
