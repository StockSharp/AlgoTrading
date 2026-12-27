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

/// <summary>Hull MA Volume Spike strategy.</summary>
public class HullMaWithVolumeSpikeStrategy : Strategy
{
	private readonly StrategyParam<int> _pHmaPeriod;
	private readonly StrategyParam<int> _pVolumeAvgPeriod;
	private readonly StrategyParam<decimal> _pVolumeThresholdFactor;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private int _cooldown;
	private HullMovingAverage _hull;
	private SimpleMovingAverage _volumeMean;
	private StandardDeviation _volumeDeviation;
	private decimal? _previousHull;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public HullMaWithVolumeSpikeStrategy()
	{
		_pHmaPeriod = Param(nameof(HmaPeriod), 9)
			.SetRange(2, 100)
			.SetDisplay("HMA Period", "Period for the Hull moving average", "Indicators");
		_pVolumeAvgPeriod = Param(nameof(VolumeAvgPeriod), 20)
			.SetRange(2, 100)
			.SetDisplay("Volume Avg Period", "Period for volume statistics", "Indicators");
		_pVolumeThresholdFactor = Param(nameof(VolumeThresholdFactor), 2m)
			.SetRange(0.1m, 10m)
			.SetDisplay("Volume Threshold Factor", "Multiplier for volume spike detection", "Signals");
		_pCooldownBars = Param(nameof(CooldownBars), 72)
			.SetRange(1, 500)
			.SetDisplay("Cooldown Bars", "Bars to wait after each order", "Risk");
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetRange(0.5m, 10m)
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Hma Period.</summary>
	public int HmaPeriod
	{
		get => _pHmaPeriod.Value;
		set => _pHmaPeriod.Value = value;
	}

	/// <summary>Volume Avg Period.</summary>
	public int VolumeAvgPeriod
	{
		get => _pVolumeAvgPeriod.Value;
		set => _pVolumeAvgPeriod.Value = value;
	}

	/// <summary>Volume Threshold Factor.</summary>
	public decimal VolumeThresholdFactor
	{
		get => _pVolumeThresholdFactor.Value;
		set => _pVolumeThresholdFactor.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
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
		_cooldown = 0;
		_previousHull = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_hull = new HullMovingAverage { Length = HmaPeriod };
		_volumeMean = new SimpleMovingAverage { Length = VolumeAvgPeriod };
		_volumeDeviation = new StandardDeviation { Length = VolumeAvgPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(0m, UnitTypes.Absolute), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
			Plot(area, _hull);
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
		var hull = CandleValue(_hull, candle);
		var mean = NumberValue(_volumeMean, candle.TotalVolume, candle.OpenTime);
		var deviation = NumberValue(_volumeDeviation, candle.TotalVolume, candle.OpenTime);
		var previous = _previousHull;
		if (_hull.IsFormed)
			_previousHull = hull;
		if (!_hull.IsFormed || !_volumeMean.IsFormed || !_volumeDeviation.IsFormed || previous is null)
			return;
		var spike = candle.TotalVolume >= mean + VolumeThresholdFactor * deviation;
		ExecuteSignals(hull > previous && spike, hull < previous && spike, hull < previous, hull > previous);
	}

	private void ExecuteSignals(bool longSignal, bool shortSignal, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? closeLong : closeShort)
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
			return;
		}
		if (cooling)
			return;
		var side = longSignal ? 1 : shortSignal ? -1 : 0;
		if (side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = CooldownBars;
		}
	}

}
