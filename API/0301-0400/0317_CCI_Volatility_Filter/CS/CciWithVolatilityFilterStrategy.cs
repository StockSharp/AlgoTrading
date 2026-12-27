namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>CCI Volatility Filter strategy.</summary>
public class CciWithVolatilityFilterStrategy : Strategy
{
	private readonly StrategyParam<int> _pCciPeriod;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<decimal> _pCciOversold;
	private readonly StrategyParam<decimal> _pCciOverbought;
	private readonly StrategyParam<int> _pSignalCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private int _cooldown;
	private CommodityChannelIndex _cci;
	private AverageTrueRange _atr;
	private SimpleMovingAverage _mean;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public CciWithVolatilityFilterStrategy()
	{
		_pCciPeriod = Param(nameof(CciPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("CCI Period", "Period for CCI calculation", "Indicators");
		_pAtrPeriod = Param(nameof(AtrPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("ATR Period", "Period for ATR calculation", "Indicators");
		_pCciOversold = Param(nameof(CciOversold), -100m)
			.SetDisplay("CCI Oversold", "CCI oversold level", "Indicators");
		_pCciOverbought = Param(nameof(CciOverbought), 100m)
			.SetDisplay("CCI Overbought", "CCI overbought level", "Indicators");
		_pSignalCooldownBars = Param(nameof(SignalCooldownBars), 24)
			.SetGreaterThanZero()
			.SetDisplay("Signal Cooldown", "Bars to wait between entries", "Trading");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Cci Period.</summary>
	public int CciPeriod
	{
		get => _pCciPeriod.Value;
		set => _pCciPeriod.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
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

	/// <summary>Signal Cooldown Bars.</summary>
	public int SignalCooldownBars
	{
		get => _pSignalCooldownBars.Value;
		set => _pSignalCooldownBars.Value = value;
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
		_cci = new CommodityChannelIndex { Length = CciPeriod };
		_atr = new AverageTrueRange { Length = AtrPeriod };
		_mean = new SimpleMovingAverage { Length = AtrPeriod };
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
		}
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
		var cci = CandleValue(_cci, candle);
		var atr = CandleValue(_atr, candle);
		if (!_atr.IsFormed)
			return;
		var mean = NumberValue(_mean, atr, candle.OpenTime);
		if (!_cci.IsFormed || !_mean.IsFormed)
			return;
		var allowed = mean <= 0m || atr <= mean * 10m;
		ExecuteSignals(allowed && cci <= CciOversold, allowed && cci >= CciOverbought, false, false);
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
				_cooldown = SignalCooldownBars;
			}
			return;
		}
		if (cooling)
			return;
		var side = longSignal ? 1 : shortSignal ? -1 : 0;
		if (side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = SignalCooldownBars;
		}
	}

}
