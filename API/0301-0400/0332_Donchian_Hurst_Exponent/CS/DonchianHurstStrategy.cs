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

/// <summary>Donchian Hurst Exponent strategy.</summary>
public class DonchianHurstStrategy : Strategy
{
	private readonly StrategyParam<int> _pDonchianPeriod;
	private readonly StrategyParam<int> _pHurstPeriod;
	private readonly StrategyParam<decimal> _pHurstThreshold;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private Highest _high;
	private Lowest _low;
	private FractalDimension _fractal;
	private decimal? _previousHigh, _previousLow;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public DonchianHurstStrategy()
	{
		_pDonchianPeriod = Param(nameof(DonchianPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Donchian Period", "Period for Donchian Channel indicator", "Indicator Settings");
		_pHurstPeriod = Param(nameof(HurstPeriod), 100)
			.SetGreaterThanZero()
			.SetDisplay("Hurst Period", "Period for Hurst Exponent calculation", "Indicator Settings");
		_pHurstThreshold = Param(nameof(HurstThreshold), 0.5m)
			.SetRange(0, 1)
			.SetDisplay("Hurst Threshold", "Minimum Hurst Exponent value for trend persistence (>0.5 is trending)", "Indicator Settings");
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop Loss percentage from entry price", "Risk Management");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Donchian Period.</summary>
	public int DonchianPeriod
	{
		get => _pDonchianPeriod.Value;
		set => _pDonchianPeriod.Value = value;
	}

	/// <summary>Hurst Period.</summary>
	public int HurstPeriod
	{
		get => _pHurstPeriod.Value;
		set => _pHurstPeriod.Value = value;
	}

	/// <summary>Hurst Threshold.</summary>
	public decimal HurstThreshold
	{
		get => _pHurstThreshold.Value;
		set => _pHurstThreshold.Value = value;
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
		_previousHigh = _previousLow = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_high = new Highest { Length = DonchianPeriod };
		_low = new Lowest { Length = DonchianPeriod };
		_fractal = new FractalDimension { Length = HurstPeriod };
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
			Plot(area, _high);
			Plot(area, _low);
			Plot(CreateChartArea(), _fractal);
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
		var high = NumberValue(_high, candle.HighPrice, candle.OpenTime);
		var low = NumberValue(_low, candle.LowPrice, candle.OpenTime);
		var dimension = CandleValue(_fractal, candle);
		var priorHigh = _previousHigh;
		var priorLow = _previousLow;
		if (_high.IsFormed && _low.IsFormed)
		{
			_previousHigh = high;
			_previousLow = low;
		}
		if (!_fractal.IsFormed || priorHigh is not decimal upper || priorLow is not decimal lower)
			return;
		var persistent = 2m - dimension > HurstThreshold;
		TradeSignals(persistent && candle.ClosePrice > upper, persistent && candle.ClosePrice < lower,
			candle.ClosePrice < (upper + lower) / 2m, candle.ClosePrice > (upper + lower) / 2m);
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
