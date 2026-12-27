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

/// <summary>Bollinger Kalman Filter strategy.</summary>
public class BollingerKalmanFilterStrategy : Strategy
{
	private readonly StrategyParam<int> _pBollingerLength;
	private readonly StrategyParam<decimal> _pBollingerDeviation;
	private readonly StrategyParam<decimal> _pKalmanQ;
	private readonly StrategyParam<decimal> _pKalmanR;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pSignalCooldownBars;
	private int _cooldown;
	private BollingerBands _bands;
	private KalmanFilter _kalman;
	private decimal? _previous;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerKalmanFilterStrategy()
	{
		_pBollingerLength = Param(nameof(BollingerLength), 20)
			.SetGreaterThanZero()
			.SetDisplay("Bollinger Length", "Length of the Bollinger Bands", "Bollinger Settings")

			.SetOptimize(10, 30, 5);
		_pBollingerDeviation = Param(nameof(BollingerDeviation), 2.0m)
			.SetGreaterThanZero()
			.SetDisplay("Bollinger Deviation", "Standard deviation multiplier for Bollinger Bands", "Bollinger Settings")

			.SetOptimize(1.5m, 2.5m, 0.5m);
		_pKalmanQ = Param(nameof(KalmanQ), 0.01m)
			.SetGreaterThanZero()
			.SetDisplay("Kalman Q", "Process noise for Kalman Filter", "Kalman Filter Settings")

			.SetOptimize(0.001m, 0.1m, 0.01m);
		_pKalmanR = Param(nameof(KalmanR), 0.1m)
			.SetGreaterThanZero()
			.SetDisplay("Kalman R", "Measurement noise for Kalman Filter", "Kalman Filter Settings")

			.SetOptimize(0.01m, 1.0m, 0.1m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSignalCooldownBars = Param(nameof(SignalCooldownBars), 3)
			.SetNotNegative()
			.SetDisplay("Signal Cooldown", "Closed candles to wait before the next entry", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Bollinger Length.</summary>
	public int BollingerLength
	{
		get => _pBollingerLength.Value;
		set => _pBollingerLength.Value = value;
	}

	/// <summary>Bollinger Deviation.</summary>
	public decimal BollingerDeviation
	{
		get => _pBollingerDeviation.Value;
		set => _pBollingerDeviation.Value = value;
	}

	/// <summary>Kalman Q.</summary>
	public decimal KalmanQ
	{
		get => _pKalmanQ.Value;
		set => _pKalmanQ.Value = value;
	}

	/// <summary>Kalman R.</summary>
	public decimal KalmanR
	{
		get => _pKalmanR.Value;
		set => _pKalmanR.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Signal Cooldown Bars.</summary>
	public int SignalCooldownBars
	{
		get => _pSignalCooldownBars.Value;
		set => _pSignalCooldownBars.Value = value;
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
		_previous = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_bands = new BollingerBands { Length = BollingerLength, Width = BollingerDeviation };
		_kalman = new KalmanFilter { ProcessNoise = KalmanQ, MeasurementNoise = KalmanR };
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
			Plot(area, _bands);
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
		var bands = (BollingerBandsValue)_bands.Process(candle);
		var estimate = CandleValue(_kalman, candle);
		var previous = _previous;
		if (_kalman.IsFormed)
			_previous = estimate;
		if (!_bands.IsFormed || !_kalman.IsFormed || previous is not decimal prior
			|| bands.MovingAverage is not decimal middle || bands.UpBand is not decimal high || bands.LowBand is not decimal low)
			return;
		TradeSignals(candle.LowPrice <= low && estimate > prior, candle.HighPrice >= high && estimate < prior,
			candle.ClosePrice >= middle, candle.ClosePrice <= middle);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (!cooling && side != 0 && Math.Sign(Position) != side)
		{
			ApplyTarget(side * Volume);
			_cooldown = SignalCooldownBars;
			return;
		}
		if (Position != 0m)
		{
			if (Position > 0m ? closeLong : closeShort)
			{
				ApplyTarget(0m);
				_cooldown = SignalCooldownBars;
			}
		}
		else if (!cooling && side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = SignalCooldownBars;
		}
	}

}
