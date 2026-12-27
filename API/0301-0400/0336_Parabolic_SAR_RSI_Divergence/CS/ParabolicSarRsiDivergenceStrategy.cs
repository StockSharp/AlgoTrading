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

/// <summary>Parabolic SAR RSI Divergence strategy.</summary>
public class ParabolicSarRsiDivergenceStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pSarAccelerationFactor;
	private readonly StrategyParam<decimal> _pSarMaxAccelerationFactor;
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<decimal> _pRsiOversold;
	private readonly StrategyParam<decimal> _pRsiOverbought;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pDivergenceLookback;
	private int _cooldown;
	private ParabolicSar _trend;
	private RelativeStrengthIndex _rsi;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ParabolicSarRsiDivergenceStrategy()
	{
		_pSarAccelerationFactor = Param(nameof(SarAccelerationFactor), 0.02m)
			.SetRange(0.01m, 0.25m)
			.SetDisplay("SAR Acceleration Factor", "Initial acceleration factor for Parabolic SAR", "Indicator Settings");
		_pSarMaxAccelerationFactor = Param(nameof(SarMaxAccelerationFactor), 0.2m)
			.SetRange(0.1m, 0.5m)
			.SetDisplay("SAR Max Acceleration Factor", "Maximum acceleration factor for Parabolic SAR", "Indicator Settings");
		_pRsiPeriod = Param(nameof(RsiPeriod), 14)
			.SetGreaterThanZero()
			.SetDisplay("RSI Period", "Period for RSI calculation", "Indicator Settings");
		_pRsiOversold = Param(nameof(RsiOversold), 30m)
			.SetDisplay("RSI Oversold", "RSI oversold level for bullish reversal detection", "Indicator Settings");
		_pRsiOverbought = Param(nameof(RsiOverbought), 70m)
			.SetDisplay("RSI Overbought", "RSI overbought level for bearish reversal detection", "Indicator Settings");
		_pCooldownBars = Param(nameof(CooldownBars), 24)
			.SetNotNegative()
			.SetDisplay("Cooldown Bars", "Closed candles to wait before another position change", "Trading");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pDivergenceLookback = Param(nameof(DivergenceLookback), 5).SetRange(2, 50);
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Sar Acceleration Factor.</summary>
	public decimal SarAccelerationFactor
	{
		get => _pSarAccelerationFactor.Value;
		set => _pSarAccelerationFactor.Value = value;
	}

	/// <summary>Sar Max Acceleration Factor.</summary>
	public decimal SarMaxAccelerationFactor
	{
		get => _pSarMaxAccelerationFactor.Value;
		set => _pSarMaxAccelerationFactor.Value = value;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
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

	/// <summary>Divergence Lookback.</summary>
	public int DivergenceLookback
	{
		get => _pDivergenceLookback.Value;
		set => _pDivergenceLookback.Value = value;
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
		_pivots.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_trend = new ParabolicSar { Acceleration = SarAccelerationFactor, AccelerationStep = SarAccelerationFactor, AccelerationMax = SarMaxAccelerationFactor };
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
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
			Plot(area, _trend);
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
		var line = CandleValue(_trend, candle);
		var rsi = CandleValue(_rsi, candle);
		var divergence = Divergence();
		var ready = _pivots.Count >= DivergenceLookback * 2;
		if (_rsi.IsFormed)
		{
			_pivots.Add((candle.HighPrice, candle.LowPrice, rsi));
			if (_pivots.Count > DivergenceLookback * 2)
				_pivots.RemoveAt(0);
		}
		if (!ready || !_trend.IsFormed || !_rsi.IsFormed)
			return;
		var lower = RsiOversold;
		var upper = RsiOverbought;
		TradeSignals(divergence > 0 && candle.ClosePrice > line && rsi < upper,
			divergence < 0 && candle.ClosePrice < line && rsi > lower,
			candle.ClosePrice < line || rsi >= upper, candle.ClosePrice > line || rsi <= lower);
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
			_cooldown = CooldownBars;
			return;
		}
		if (Position != 0m)
		{
			if (Position > 0m ? closeLong : closeShort)
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
		}
		else if (!cooling && side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = CooldownBars;
		}
	}

	private readonly List<(decimal high, decimal low, decimal rsi)> _pivots = [];
	private int Divergence()
	{
		var n = DivergenceLookback;
		if (_pivots.Count < n * 2)
			return 0;
		var old = _pivots.Take(n).ToArray();
		var recent = _pivots.Skip(n).ToArray();
		var oldLow = old.OrderBy(x => x.low).First();
		var newLow = recent.OrderBy(x => x.low).First();
		var oldHigh = old.OrderByDescending(x => x.high).First();
		var newHigh = recent.OrderByDescending(x => x.high).First();
		if (newLow.low < oldLow.low && newLow.rsi > oldLow.rsi)
			return 1;
		return newHigh.high > oldHigh.high && newHigh.rsi < oldHigh.rsi ? -1 : 0;
	}

}
