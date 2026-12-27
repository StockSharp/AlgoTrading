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

/// <summary>Volatility Adjusted Momentum strategy.</summary>
public class VolatilityAdjustedMomentumStrategy : Strategy
{
	private readonly StrategyParam<int> _pMomentumPeriod;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<int> _pLookbackPeriod;
	private readonly StrategyParam<decimal> _pDeviationMultiplier;
	private readonly StrategyParam<Unit> _pStopLoss;
	private readonly StrategyParam<DataType> _pCandleType;
	private Momentum _momentum;
	private AverageTrueRange _atr;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private readonly Queue<decimal> _samples = [];

	/// <summary>Initializes the strategy parameters.</summary>
	public VolatilityAdjustedMomentumStrategy()
	{
		_pMomentumPeriod = Param(nameof(MomentumPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("Momentum Period", "Period for Momentum indicator", "Indicator Parameters")

			.SetOptimize(10, 30, 2);
		_pAtrPeriod = Param(nameof(AtrPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("ATR Period", "Period for Average True Range indicator", "Indicator Parameters")

			.SetOptimize(10, 30, 2);
		_pLookbackPeriod = Param(nameof(LookbackPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Lookback Period", "Period for statistics calculation", "Strategy Parameters")

			.SetOptimize(10, 50, 5);
		_pDeviationMultiplier = Param(nameof(DeviationMultiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Deviation Multiplier", "Standard deviation multiplier for breakout detection", "Strategy Parameters")

			.SetOptimize(1m, 3m, 0.5m);
		_pStopLoss = Param(nameof(StopLoss), new Unit(2, UnitTypes.Absolute))
			.SetDisplay("Stop Loss", "Stop loss value in ATRs", "Risk Management");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Momentum Period.</summary>
	public int MomentumPeriod
	{
		get => _pMomentumPeriod.Value;
		set => _pMomentumPeriod.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Lookback Period.</summary>
	public int LookbackPeriod
	{
		get => _pLookbackPeriod.Value;
		set => _pLookbackPeriod.Value = value;
	}

	/// <summary>Deviation Multiplier.</summary>
	public decimal DeviationMultiplier
	{
		get => _pDeviationMultiplier.Value;
		set => _pDeviationMultiplier.Value = value;
	}

	/// <summary>Stop Loss.</summary>
	public Unit StopLoss
	{
		get => _pStopLoss.Value;
		set => _pStopLoss.Value = value;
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
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_momentum = new Momentum { Length = MomentumPeriod };
		_atr = new AverageTrueRange { Length = AtrPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(0m, UnitTypes.Absolute), StopLoss, isStopTrailing: true, useMarketOrders: true, isLocalStop: true);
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
			Plot(CreateChartArea(), _momentum);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var momentum = CandleValue(_momentum, candle);
		var atr = CandleValue(_atr, candle);
		if (!_momentum.IsFormed || !_atr.IsFormed || atr <= 0m)
			return;
		var indicatorValue = momentum / atr;
		var value = indicatorValue;
		_samples.Enqueue(value);
		if (_samples.Count > LookbackPeriod)
			_samples.Dequeue();
		if (_samples.Count < LookbackPeriod)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var lower = mean - DeviationMultiplier * sd;
		var upper = mean + DeviationMultiplier * sd;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? value <= mean : value >= mean)
			{
				ApplyTarget(0m);
			}
			return;
		}
		if (sd <= 0m)
			return;
		var side = value > 0m && value > upper ? 1 : value < 0m && value < lower ? -1 : 0;
		if (side == 0)
			return;
		ApplyTarget(side * Volume);
	}
}
