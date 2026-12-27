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

/// <summary>MACD Volume Cluster strategy.</summary>
public class MacdVolumeClusterStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastMacdPeriod;
	private readonly StrategyParam<int> _pSlowMacdPeriod;
	private readonly StrategyParam<int> _pMacdSignalPeriod;
	private readonly StrategyParam<int> _pVolumePeriod;
	private readonly StrategyParam<decimal> _pVolumeDeviationFactor;
	private readonly StrategyParam<DataType> _pCandleType;
	private MovingAverageConvergenceDivergenceSignal _macd;
	private SimpleMovingAverage _mean;
	private StandardDeviation _sd;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public MacdVolumeClusterStrategy()
	{
		_pFastMacdPeriod = Param(nameof(FastMacdPeriod), 12)
		.SetGreaterThanZero()
		.SetDisplay("Fast MACD Period", "Period for fast EMA in MACD calculation", "MACD Settings")

		.SetOptimize(8, 16, 2);
		_pSlowMacdPeriod = Param(nameof(SlowMacdPeriod), 26)
		.SetGreaterThanZero()
		.SetDisplay("Slow MACD Period", "Period for slow EMA in MACD calculation", "MACD Settings")

		.SetOptimize(20, 30, 2);
		_pMacdSignalPeriod = Param(nameof(MacdSignalPeriod), 9)
		.SetGreaterThanZero()
		.SetDisplay("MACD Signal Period", "Period for signal line in MACD calculation", "MACD Settings")

		.SetOptimize(7, 12, 1);
		_pVolumePeriod = Param(nameof(VolumePeriod), 20)
		.SetGreaterThanZero()
		.SetDisplay("Volume Period", "Period for volume moving average calculation", "Volume Settings")

		.SetOptimize(10, 30, 5);
		_pVolumeDeviationFactor = Param(nameof(VolumeDeviationFactor), 2.0m)
		.SetGreaterThanZero()
		.SetDisplay("Volume Deviation Factor", "Factor multiplied by standard deviation to detect volume spikes", "Volume Settings")

		.SetOptimize(1.5m, 3.0m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Fast Macd Period.</summary>
	public int FastMacdPeriod
	{
		get => _pFastMacdPeriod.Value;
		set => _pFastMacdPeriod.Value = value;
	}

	/// <summary>Slow Macd Period.</summary>
	public int SlowMacdPeriod
	{
		get => _pSlowMacdPeriod.Value;
		set => _pSlowMacdPeriod.Value = value;
	}

	/// <summary>Macd Signal Period.</summary>
	public int MacdSignalPeriod
	{
		get => _pMacdSignalPeriod.Value;
		set => _pMacdSignalPeriod.Value = value;
	}

	/// <summary>Volume Period.</summary>
	public int VolumePeriod
	{
		get => _pVolumePeriod.Value;
		set => _pVolumePeriod.Value = value;
	}

	/// <summary>Volume Deviation Factor.</summary>
	public decimal VolumeDeviationFactor
	{
		get => _pVolumeDeviationFactor.Value;
		set => _pVolumeDeviationFactor.Value = value;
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
		_macd = new MovingAverageConvergenceDivergenceSignal();
		_macd.Macd.ShortMa.Length = FastMacdPeriod;
		_macd.Macd.LongMa.Length = SlowMacdPeriod;
		_macd.SignalMa.Length = MacdSignalPeriod;
		_mean = new SimpleMovingAverage { Length = VolumePeriod };
		_sd = new StandardDeviation { Length = VolumePeriod };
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
			Plot(CreateChartArea(), _macd);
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
		var result = (MovingAverageConvergenceDivergenceSignalValue)_macd.Process(candle);
		var mean = NumberValue(_mean, candle.TotalVolume, candle.OpenTime);
		var sd = NumberValue(_sd, candle.TotalVolume, candle.OpenTime);
		if (!_macd.IsFormed || !_mean.IsFormed || !_sd.IsFormed || result.Macd is not decimal macd || result.Signal is not decimal signal)
			return;
		var spike = candle.TotalVolume > mean + VolumeDeviationFactor * sd;
		TradeSignals(macd > signal && spike, macd < signal && spike, macd < signal, macd > signal);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (side != 0 && Math.Sign(Position) != side)
		{
			ApplyTarget(side * Volume);
			return;
		}
		if (Position > 0m ? closeLong : Position < 0m && closeShort)
			ApplyTarget(0m);
	}

}
