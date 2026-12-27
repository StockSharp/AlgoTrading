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

/// <summary>VWAP ADX Trend Strength strategy.</summary>
public class VwapWithAdxTrendStrengthStrategy : Strategy
{
	private readonly StrategyParam<int> _pAdxPeriod;
	private readonly StrategyParam<decimal> _pAdxThreshold;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private int _cooldown;
	private AverageDirectionalIndex _adx;
	private decimal _weightedPrice;
	private decimal _totalVolume;
	private DateTime _lastTime;
	private IChartLineElement _vwapLine;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public VwapWithAdxTrendStrengthStrategy()
	{
		_pAdxPeriod = Param(nameof(AdxPeriod), 14)
			.SetRange(2, 100)
			.SetDisplay("ADX Period", "Period for ADX calculation", "Indicators");
		_pAdxThreshold = Param(nameof(AdxThreshold), 25m)
			.SetRange(1m, 100m)
			.SetDisplay("ADX Threshold", "Threshold for strong trend identification", "Signals");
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

	/// <summary>Adx Period.</summary>
	public int AdxPeriod
	{
		get => _pAdxPeriod.Value;
		set => _pAdxPeriod.Value = value;
	}

	/// <summary>Adx Threshold.</summary>
	public decimal AdxThreshold
	{
		get => _pAdxThreshold.Value;
		set => _pAdxThreshold.Value = value;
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
		_vwapLine = null;
		_lastTime = default;
		_pendingOrder = null;
		_cooldown = 0;
		_weightedPrice = 0m;
		_totalVolume = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_adx = new AverageDirectionalIndex { Length = AdxPeriod };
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
			_vwapLine = area.Chart.CreateLineElement();
			_vwapLine.FullTitle = "VWAP";
			area.Chart.AddElement(area, _vwapLine);
			Plot(CreateChartArea(), _adx);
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
		_weightedPrice += (candle.HighPrice + candle.LowPrice + candle.ClosePrice) / 3m * candle.TotalVolume;
		_totalVolume += candle.TotalVolume;
		var result = (AverageDirectionalIndexValue)_adx.Process(candle);
		if (!_adx.IsFormed || _totalVolume <= 0m || result.MovingAverage is not decimal adx
			|| result.Dx.Plus is not decimal plus || result.Dx.Minus is not decimal minus)
			return;
		var vwap = _weightedPrice / _totalVolume;
		if (_vwapLine is not null)
		{
			var chart = GetChart();
			var data = chart.CreateData();
			data.Group(candle.OpenTime).Add(_vwapLine, (double)vwap, double.NaN);
			chart.Draw(data);
		}
		ExecuteSignals(adx >= AdxThreshold && plus > minus && candle.ClosePrice > vwap,
			adx >= AdxThreshold && plus < minus && candle.ClosePrice < vwap,
			candle.ClosePrice <= vwap || adx < AdxThreshold * .8m || plus < minus,
			candle.ClosePrice >= vwap || adx < AdxThreshold * .8m || plus > minus);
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
