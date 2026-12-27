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

/// <summary>Keltner Kalman Filter strategy.</summary>
public class KeltnerKalmanStrategy : Strategy
{
	private readonly StrategyParam<int> _pEmaPeriod;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<decimal> _pAtrMultiplier;
	private readonly StrategyParam<decimal> _pKalmanProcessNoise;
	private readonly StrategyParam<decimal> _pKalmanMeasurementNoise;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private KalmanFilter _kalman;
	private readonly List<decimal> _estimates = [];
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public KeltnerKalmanStrategy()
	{
		_pEmaPeriod = Param(nameof(EmaPeriod), 20)
		.SetDisplay("EMA Period", "EMA period for Keltner Channel", "Keltner Channel")

		.SetOptimize(10, 30, 5);
		_pAtrPeriod = Param(nameof(AtrPeriod), 14)
		.SetDisplay("ATR Period", "ATR period for Keltner Channel", "Keltner Channel")

		.SetOptimize(10, 20, 2);
		_pAtrMultiplier = Param(nameof(AtrMultiplier), 2.0m)
		.SetDisplay("ATR Multiplier", "ATR multiplier for Keltner Channel", "Keltner Channel")

		.SetOptimize(1.5m, 3.0m, 0.5m);
		_pKalmanProcessNoise = Param(nameof(KalmanProcessNoise), 0.01m)
		.SetDisplay("Kalman Process Noise (Q)", "Kalman filter process noise parameter", "Kalman Filter")

		.SetOptimize(0.001m, 0.1m, 0.005m);
		_pKalmanMeasurementNoise = Param(nameof(KalmanMeasurementNoise), 0.1m)
		.SetDisplay("Kalman Measurement Noise (R)", "Kalman filter measurement noise parameter", "Kalman Filter")

		.SetOptimize(0.01m, 1.0m, 0.05m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Ema Period.</summary>
	public int EmaPeriod
	{
		get => _pEmaPeriod.Value;
		set => _pEmaPeriod.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Atr Multiplier.</summary>
	public decimal AtrMultiplier
	{
		get => _pAtrMultiplier.Value;
		set => _pAtrMultiplier.Value = value;
	}

	/// <summary>Kalman Process Noise.</summary>
	public decimal KalmanProcessNoise
	{
		get => _pKalmanProcessNoise.Value;
		set => _pKalmanProcessNoise.Value = value;
	}

	/// <summary>Kalman Measurement Noise.</summary>
	public decimal KalmanMeasurementNoise
	{
		get => _pKalmanMeasurementNoise.Value;
		set => _pKalmanMeasurementNoise.Value = value;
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
		_estimates.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_ema = new ExponentialMovingAverage { Length = EmaPeriod };
		_atr = new AverageTrueRange { Length = AtrPeriod };
		_kalman = new KalmanFilter { ProcessNoise = KalmanProcessNoise, MeasurementNoise = KalmanMeasurementNoise };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(2m, UnitTypes.Percent), new Unit(2m, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
			Plot(area, _ema);
			Plot(area, _kalman);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var mean = CandleValue(_ema, candle);
		var atr = CandleValue(_atr, candle);
		var estimate = CandleValue(_kalman, candle);
		_estimates.Add(estimate);
		if (_estimates.Count > 10)
			_estimates.RemoveAt(0);
		if (!_ema.IsFormed || !_atr.IsFormed || !_kalman.IsFormed || _estimates.Count < 10)
			return;
		var sum = _estimates.Select((value, i) => (i - 4.5m) * value).Sum();
		var slope = sum / 82.5m;
		TradeSignals(candle.ClosePrice > mean + AtrMultiplier * atr && slope > 0m,
			candle.ClosePrice < mean - AtrMultiplier * atr && slope < 0m,
			candle.ClosePrice <= mean || slope <= 0m, candle.ClosePrice >= mean || slope >= 0m);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (Position > 0m ? closeLong : Position < 0m && closeShort)
			ApplyTarget(0m);
		else if (side != 0)
		{
			ApplyTarget(side * Volume);
		}
	}

}
