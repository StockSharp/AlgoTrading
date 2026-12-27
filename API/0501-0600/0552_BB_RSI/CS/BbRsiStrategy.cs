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

/// <summary>BB RSI strategy.</summary>
public class BbRsiStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBbPeriod;
	private readonly StrategyParam<decimal> _pBbDeviation;
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<decimal> _pRsiBuyLevel;
	private readonly StrategyParam<decimal> _pRsiExitLevel;
	private readonly StrategyParam<decimal> _pTrailingStep;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private RelativeStrengthIndex _rsi;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BbRsiStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pBbPeriod = Param(nameof(BbPeriod), 20).SetGreaterThanZero()
			.SetDisplay("BB Period", "Bollinger Bands period", "Bollinger Bands")

			.SetOptimize(10, 50, 5);
		_pBbDeviation = Param(nameof(BbDeviation), 1.5m).SetRange(0.5m, 5m)
			.SetDisplay("BB Deviation", "Bollinger Bands deviation", "Bollinger Bands")

			.SetOptimize(1m, 4m, 0.5m);
		_pRsiPeriod = Param(nameof(RsiPeriod), 13).SetGreaterThanZero()
			.SetDisplay("RSI Period", "RSI calculation period", "RSI")

			.SetOptimize(7, 21, 2);
		_pRsiBuyLevel = Param(nameof(RsiBuyLevel), 48m).SetRange(0m, 100m)
			.SetDisplay("RSI Buy Level", "RSI threshold to enter long", "RSI")

			.SetOptimize(20m, 40m, 5m);
		_pRsiExitLevel = Param(nameof(RsiExitLevel), 52m).SetRange(0m, 100m)
			.SetDisplay("RSI Exit Level", "RSI threshold to exit long", "RSI")

			.SetOptimize(60m, 80m, 5m);
		_pTrailingStep = Param(nameof(TrailingStep), 2m).SetRange(0.1m, 20m)
			.SetDisplay("Trailing Step %", "Trailing stop step percent", "Risk")

			.SetOptimize(0.5m, 5m, 0.5m);
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Bb Period.</summary>
	public int BbPeriod
	{
		get => _pBbPeriod.Value;
		set => _pBbPeriod.Value = value;
	}

	/// <summary>Bb Deviation.</summary>
	public decimal BbDeviation
	{
		get => _pBbDeviation.Value;
		set => _pBbDeviation.Value = value;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
	}

	/// <summary>Rsi Buy Level.</summary>
	public decimal RsiBuyLevel
	{
		get => _pRsiBuyLevel.Value;
		set => _pRsiBuyLevel.Value = value;
	}

	/// <summary>Rsi Exit Level.</summary>
	public decimal RsiExitLevel
	{
		get => _pRsiExitLevel.Value;
		set => _pRsiExitLevel.Value = value;
	}

	/// <summary>Trailing Step.</summary>
	public decimal TrailingStep
	{
		get => _pTrailingStep.Value;
		set => _pTrailingStep.Value = value;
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
		_peak = 0m;

	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new SimpleMovingAverage { Length = BbPeriod };
		_deviation = new StandardDeviation { Length = BbPeriod };
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _mean);
			Plot(CreateChartArea(), _rsi);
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
		var mean = CandleValue(_mean, candle);
		var width = CandleValue(_deviation, candle) * BbDeviation;
		var rsi = CandleValue(_rsi, candle);
		if (!_mean.IsFormed || !_rsi.IsFormed)
			return;
		var isBuy = candle.ClosePrice < mean - width && rsi < RsiBuyLevel;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		decimal? target = null;
		if (Position > 0m && (rsi > RsiExitLevel || candle.ClosePrice <= _peak * (1m - TrailingStep / 100m)))
			target = 0m;
		if (isBuy && Position <= 0m)
			target = Volume;
		if (target is decimal next && next != Position)
		{
			ApplyTarget(next);
			if (next != 0m)
				_peak = candle.ClosePrice;
		}
	}

}
