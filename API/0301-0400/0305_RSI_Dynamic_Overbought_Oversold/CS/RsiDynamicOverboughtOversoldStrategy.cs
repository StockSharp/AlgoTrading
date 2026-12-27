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

/// <summary>RSI Dynamic Overbought Oversold strategy.</summary>
public class RsiDynamicOverboughtOversoldStrategy : Strategy
{
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<int> _pMovingAvgPeriod;
	private readonly StrategyParam<decimal> _pStdDevMultiplier;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private RelativeStrengthIndex _rsi;
	private SimpleMovingAverage _priceMean;
	private SimpleMovingAverage _rsiMean;
	private StandardDeviation _rsiDeviation;
	private int _cooldown;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public RsiDynamicOverboughtOversoldStrategy()
	{
		_pRsiPeriod = Param(nameof(RsiPeriod), 14)
			.SetRange(2, 100)
			.SetDisplay("RSI Period", "Period for RSI calculation", "Indicators");
		_pMovingAvgPeriod = Param(nameof(MovingAvgPeriod), 50)
			.SetRange(5, 200)
			.SetDisplay("Average Period", "Period for moving averages and RSI volatility", "Indicators");
		_pStdDevMultiplier = Param(nameof(StdDevMultiplier), 2m)
			.SetRange(0.1m, 5m)
			.SetDisplay("StdDev Multiplier", "Multiplier for the dynamic RSI bands", "Signals");
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetRange(0.5m, 10m)
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk");
		_pCooldownBars = Param(nameof(CooldownBars), 48)
			.SetRange(1, 500)
			.SetDisplay("Cooldown Bars", "Bars to wait after each order", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles for the strategy", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
	}

	/// <summary>Moving Avg Period.</summary>
	public int MovingAvgPeriod
	{
		get => _pMovingAvgPeriod.Value;
		set => _pMovingAvgPeriod.Value = value;
	}

	/// <summary>Std Dev Multiplier.</summary>
	public decimal StdDevMultiplier
	{
		get => _pStdDevMultiplier.Value;
		set => _pStdDevMultiplier.Value = value;
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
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
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
		_priceMean = new SimpleMovingAverage { Length = MovingAvgPeriod };
		_rsiMean = new SimpleMovingAverage { Length = MovingAvgPeriod };
		_rsiDeviation = new StandardDeviation { Length = MovingAvgPeriod };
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
			Plot(area, _priceMean);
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
		var rsi = CandleValue(_rsi, candle);
		var priceMean = CandleValue(_priceMean, candle);
		if (!_rsi.IsFormed)
			return;
		var mean = NumberValue(_rsiMean, rsi, candle.OpenTime);
		var deviation = NumberValue(_rsiDeviation, rsi, candle.OpenTime);
		if (!_priceMean.IsFormed || !_rsiMean.IsFormed || !_rsiDeviation.IsFormed)
			return;
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade || cooling)
			return;
		var price = candle.ClosePrice;
		if (Position != 0m)
		{
			if (Position > 0m ? rsi >= mean || price < priceMean * .995m : rsi <= mean || price > priceMean * 1.005m)
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
			return;
		}
		var side = rsi <= Math.Max(mean - StdDevMultiplier * deviation, 15m) && price >= priceMean * .995m ? 1
			: rsi >= Math.Min(mean + StdDevMultiplier * deviation, 85m) && price <= priceMean * 1.005m ? -1 : 0;
		if (side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = CooldownBars;
		}
	}

}
