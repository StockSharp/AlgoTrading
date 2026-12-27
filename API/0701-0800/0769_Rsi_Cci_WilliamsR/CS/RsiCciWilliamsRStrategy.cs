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

/// <summary>Rsi Cci Williams R strategy.</summary>
public class RsiCciWilliamsRStrategy : Strategy
{
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<int> _pCciPeriod;
	private readonly StrategyParam<int> _pWilliamsRPeriod;
	private readonly StrategyParam<decimal> _pRsiOversold;
	private readonly StrategyParam<decimal> _pRsiOverbought;
	private readonly StrategyParam<decimal> _pCciOversold;
	private readonly StrategyParam<decimal> _pCciOverbought;
	private readonly StrategyParam<decimal> _pWilliamsOversold;
	private readonly StrategyParam<decimal> _pWilliamsOverbought;
	private readonly StrategyParam<decimal> _pTakeProfitPercent;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private RelativeStrengthIndex _rsi;
	private CommodityChannelIndex _cci;
	private WilliamsR _williams;
	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;

	/// <summary>Initializes the strategy parameters.</summary>
	public RsiCciWilliamsRStrategy()
	{
		_pRsiPeriod = Param(nameof(RsiPeriod), 14).SetGreaterThanZero()
			.SetDisplay("Rsi Period", "Rsi Period", "Strategy");
		_pCciPeriod = Param(nameof(CciPeriod), 20).SetGreaterThanZero()
			.SetDisplay("Cci Period", "Cci Period", "Strategy");
		_pWilliamsRPeriod = Param(nameof(WilliamsRPeriod), 14).SetGreaterThanZero()
			.SetDisplay("Williams RPeriod", "Williams RPeriod", "Strategy");
		_pRsiOversold = Param(nameof(RsiOversold), 30m)
			.SetDisplay("Rsi Oversold", "Rsi Oversold", "Strategy");
		_pRsiOverbought = Param(nameof(RsiOverbought), 70m)
			.SetDisplay("Rsi Overbought", "Rsi Overbought", "Strategy");
		_pCciOversold = Param(nameof(CciOversold), -100m)
			.SetDisplay("Cci Oversold", "Cci Oversold", "Strategy");
		_pCciOverbought = Param(nameof(CciOverbought), 100m)
			.SetDisplay("Cci Overbought", "Cci Overbought", "Strategy");
		_pWilliamsOversold = Param(nameof(WilliamsOversold), -80m)
			.SetDisplay("Williams Oversold", "Williams Oversold", "Strategy");
		_pWilliamsOverbought = Param(nameof(WilliamsOverbought), -20m)
			.SetDisplay("Williams Overbought", "Williams Overbought", "Strategy");
		_pTakeProfitPercent = Param(nameof(TakeProfitPercent), 2m)
			.SetDisplay("Take Profit Percent", "Take Profit Percent", "Strategy");
		_pStopLossPercent = Param(nameof(StopLossPercent), 1m)
			.SetDisplay("Stop Loss Percent", "Stop Loss Percent", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(45).TimeFrame())
			.SetDisplay("Candle Type", "Candle Type", "Strategy");
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
	}

	/// <summary>Cci Period.</summary>
	public int CciPeriod
	{
		get => _pCciPeriod.Value;
		set => _pCciPeriod.Value = value;
	}

	/// <summary>Williams RPeriod.</summary>
	public int WilliamsRPeriod
	{
		get => _pWilliamsRPeriod.Value;
		set => _pWilliamsRPeriod.Value = value;
	}

	/// <summary>Rsi Oversold.</summary>
	public decimal RsiOversold
	{
		get => _pRsiOversold.Value;
		set => _pRsiOversold.Value = value;
	}

	/// <summary>Rsi Overbought.</summary>
	public decimal RsiOverbought
	{
		get => _pRsiOverbought.Value;
		set => _pRsiOverbought.Value = value;
	}

	/// <summary>Cci Oversold.</summary>
	public decimal CciOversold
	{
		get => _pCciOversold.Value;
		set => _pCciOversold.Value = value;
	}

	/// <summary>Cci Overbought.</summary>
	public decimal CciOverbought
	{
		get => _pCciOverbought.Value;
		set => _pCciOverbought.Value = value;
	}

	/// <summary>Williams Oversold.</summary>
	public decimal WilliamsOversold
	{
		get => _pWilliamsOversold.Value;
		set => _pWilliamsOversold.Value = value;
	}

	/// <summary>Williams Overbought.</summary>
	public decimal WilliamsOverbought
	{
		get => _pWilliamsOverbought.Value;
		set => _pWilliamsOverbought.Value = value;
	}

	/// <summary>Take Profit Percent.</summary>
	public decimal TakeProfitPercent
	{
		get => _pTakeProfitPercent.Value;
		set => _pTakeProfitPercent.Value = value;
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
		_bars.Clear();
		_lastTime = default;
		_pendingOrder = null;
		_capacity = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_capacity = Math.Max(8, new[] { RsiPeriod, CciPeriod, WilliamsRPeriod }.Max() * 3 + 8);
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
		_cci = new CommodityChannelIndex { Length = CciPeriod };
		_williams = new WilliamsR { Length = WilliamsRPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(TakeProfitPercent, UnitTypes.Percent), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
			Plot(CreateChartArea(), _rsi);
			Plot(CreateChartArea(), _cci);
			Plot(CreateChartArea(), _williams);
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
		_bars.Add(candle);
		if (_bars.Count > _capacity)
			_bars.RemoveAt(0);
		var rsi = CandleValue(_rsi, candle);
		var cci = CandleValue(_cci, candle);
		var williams = CandleValue(_williams, candle);
		if (!_rsi.IsFormed || !_cci.IsFormed || !_williams.IsFormed || !CanTrade || Position != 0m)
			return;
		if (rsi < RsiOversold && cci < CciOversold && williams < WilliamsOversold)
			ApplyTarget(Volume);
		else if (rsi > RsiOverbought && cci > CciOverbought && williams > WilliamsOverbought)
			ApplyTarget(-Volume);
	}
}
