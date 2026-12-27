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

/// <summary>Williams R Momentum strategy.</summary>
public class WilliamsPercentRWithMomentumStrategy : Strategy
{
	private readonly StrategyParam<int> _pWilliamsRPeriod;
	private readonly StrategyParam<int> _pMomentumPeriod;
	private readonly StrategyParam<decimal> _pWilliamsROversold;
	private readonly StrategyParam<decimal> _pWilliamsROverbought;
	private readonly StrategyParam<DataType> _pCandleType;

	private WilliamsR _williams;
	private Momentum _momentum;
	private SimpleMovingAverage _mean;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public WilliamsPercentRWithMomentumStrategy()
	{
		_pWilliamsRPeriod = Param(nameof(WilliamsRPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("Williams %R Period", "Period for Williams %R calculation", "Indicators")

			.SetOptimize(5, 30, 5);
		_pMomentumPeriod = Param(nameof(MomentumPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("Momentum Period", "Period for Momentum calculation", "Indicators")

			.SetOptimize(5, 30, 5);
		_pWilliamsROversold = Param(nameof(WilliamsROversold), -80m)
			.SetDisplay("Williams %R Oversold", "Williams %R oversold level", "Indicators")

			.SetOptimize(-90, -70, 5);
		_pWilliamsROverbought = Param(nameof(WilliamsROverbought), -20m)
			.SetDisplay("Williams %R Overbought", "Williams %R overbought level", "Indicators")

			.SetOptimize(-30, -10, 5);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Williams RPeriod.</summary>
	public int WilliamsRPeriod
	{
		get => _pWilliamsRPeriod.Value;
		set => _pWilliamsRPeriod.Value = value;
	}

	/// <summary>Momentum Period.</summary>
	public int MomentumPeriod
	{
		get => _pMomentumPeriod.Value;
		set => _pMomentumPeriod.Value = value;
	}

	/// <summary>Williams ROversold.</summary>
	public decimal WilliamsROversold
	{
		get => _pWilliamsROversold.Value;
		set => _pWilliamsROversold.Value = value;
	}

	/// <summary>Williams ROverbought.</summary>
	public decimal WilliamsROverbought
	{
		get => _pWilliamsROverbought.Value;
		set => _pWilliamsROverbought.Value = value;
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
		_williams = new WilliamsR { Length = WilliamsRPeriod };
		_momentum = new Momentum { Length = MomentumPeriod };
		_mean = new SimpleMovingAverage { Length = MomentumPeriod };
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
			Plot(CreateChartArea(), _williams);
			Plot(CreateChartArea(), _momentum);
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
		var r = CandleValue(_williams, candle);
		var momentum = CandleValue(_momentum, candle);
		if (!_momentum.IsFormed)
			return;
		var mean = NumberValue(_mean, momentum, candle.OpenTime);
		if (!_williams.IsFormed || !_mean.IsFormed || !CanTrade)
			return;
		var side = r < WilliamsROversold && momentum > mean ? 1 : r > WilliamsROverbought && momentum <= mean ? -1 : 0;
		if (side != 0 && Math.Sign(Position) != side)
			ApplyTarget(side * Volume);
		else if (Position > 0m ? r > -50m : Position < 0m && r < -50m)
			ApplyTarget(0m);
	}

}
