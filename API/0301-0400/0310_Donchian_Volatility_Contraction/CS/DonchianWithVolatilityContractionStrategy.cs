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

/// <summary>Donchian Volatility Contraction strategy.</summary>
public class DonchianWithVolatilityContractionStrategy : Strategy
{
	private readonly StrategyParam<int> _pDonchianPeriod;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<decimal> _pVolatilityFactor;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private int _cooldown;
	private Highest _high;
	private Lowest _low;
	private AverageTrueRange _atr;
	private SimpleMovingAverage _mean;
	private StandardDeviation _sd;
	private decimal _upper, _lower, _width, _average, _deviation;
	private bool _previousReady;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public DonchianWithVolatilityContractionStrategy()
	{
		_pDonchianPeriod = Param(nameof(DonchianPeriod), 20)
			.SetRange(2, 100)
			.SetDisplay("Donchian Period", "Period for the Donchian channel", "Indicators");
		_pAtrPeriod = Param(nameof(AtrPeriod), 14)
			.SetRange(2, 100)
			.SetDisplay("ATR Period", "Period for the ATR", "Indicators");
		_pVolatilityFactor = Param(nameof(VolatilityFactor), 2m)
			.SetRange(0.1m, 5m)
			.SetDisplay("Volatility Factor", "Standard deviation multiplier for contraction detection", "Signals");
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

	/// <summary>Donchian Period.</summary>
	public int DonchianPeriod
	{
		get => _pDonchianPeriod.Value;
		set => _pDonchianPeriod.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Volatility Factor.</summary>
	public decimal VolatilityFactor
	{
		get => _pVolatilityFactor.Value;
		set => _pVolatilityFactor.Value = value;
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
		_upper = _lower = _width = _average = _deviation = 0m;
		_previousReady = false;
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
		_atr = new AverageTrueRange { Length = AtrPeriod };
		_mean = new SimpleMovingAverage { Length = DonchianPeriod };
		_sd = new StandardDeviation { Length = DonchianPeriod };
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
		var upper = NumberValue(_high, candle.HighPrice, candle.OpenTime);
		var lower = NumberValue(_low, candle.LowPrice, candle.OpenTime);
		var atr = CandleValue(_atr, candle);
		var width = upper - lower;
		var mean = 0m;
		var deviation = 0m;
		if (_high.IsFormed && _low.IsFormed)
		{
			mean = NumberValue(_mean, width, candle.OpenTime);
			deviation = NumberValue(_sd, width, candle.OpenTime);
		}
		var ready = _previousReady && _atr.IsFormed;
		var contraction = _width <= Math.Max(_average - VolatilityFactor * _deviation, Security.PriceStep ?? 0m);
		var middle = (_upper + _lower) / 2m;
		var goLong = contraction && candle.ClosePrice >= _upper + atr * .05m;
		var goShort = contraction && candle.ClosePrice <= _lower - atr * .05m;
		_upper = upper;
		_lower = lower;
		_width = width;
		_average = mean;
		_deviation = deviation;
		_previousReady = _mean.IsFormed && _sd.IsFormed;
		if (ready)
			ExecuteSignals(goLong, goShort, candle.ClosePrice <= middle, candle.ClosePrice >= middle);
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
