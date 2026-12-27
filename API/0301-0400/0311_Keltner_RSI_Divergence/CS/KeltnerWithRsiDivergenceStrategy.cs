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

/// <summary>Keltner RSI Divergence strategy.</summary>
public class KeltnerWithRsiDivergenceStrategy : Strategy
{
	private readonly StrategyParam<int> _pEmaPeriod;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<decimal> _pAtrMultiplier;
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pDivergenceLookback;
	private int _cooldown;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private RelativeStrengthIndex _rsi;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public KeltnerWithRsiDivergenceStrategy()
	{
		_pEmaPeriod = Param(nameof(EmaPeriod), 20)
			.SetRange(2, 100)
			.SetDisplay("EMA Period", "Period for EMA calculation", "Indicators");
		_pAtrPeriod = Param(nameof(AtrPeriod), 14)
			.SetRange(2, 100)
			.SetDisplay("ATR Period", "Period for ATR calculation", "Indicators");
		_pAtrMultiplier = Param(nameof(AtrMultiplier), 2m)
			.SetRange(0.1m, 10m)
			.SetDisplay("ATR Multiplier", "Multiplier for the Keltner band width", "Indicators");
		_pRsiPeriod = Param(nameof(RsiPeriod), 14)
			.SetRange(2, 100)
			.SetDisplay("RSI Period", "Period for RSI calculation", "Indicators");
		_pCooldownBars = Param(nameof(CooldownBars), 72)
			.SetRange(1, 500)
			.SetDisplay("Cooldown Bars", "Bars to wait after each order", "Risk");
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetRange(0.5m, 10m)
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pDivergenceLookback = Param(nameof(DivergenceLookback), 5).SetRange(2, 50);
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Ema Period.</summary>
	public int EmaPeriod
	{
		get => _pEmaPeriod.Value;
		set => _pEmaPeriod.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Atr Multiplier.</summary>
	public decimal AtrMultiplier
	{
		get => _pAtrMultiplier.Value;
		set => _pAtrMultiplier.Value = value;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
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
		_ema = new ExponentialMovingAverage { Length = EmaPeriod };
		_atr = new AverageTrueRange { Length = AtrPeriod };
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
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
			Plot(area, _ema);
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
		var mean = CandleValue(_ema, candle);
		var atr = CandleValue(_atr, candle);
		var rsi = CandleValue(_rsi, candle);
		var divergence = Divergence();
		var ready = _pivots.Count >= DivergenceLookback * 2;
		if (_rsi.IsFormed)
		{
			_pivots.Add((candle.HighPrice, candle.LowPrice, rsi));
			if (_pivots.Count > DivergenceLookback * 2)
				_pivots.RemoveAt(0);
		}
		if (!ready || !_ema.IsFormed || !_atr.IsFormed || !_rsi.IsFormed)
			return;
		ExecuteSignals(candle.ClosePrice <= mean - AtrMultiplier * atr + atr * .1m && divergence > 0,
			candle.ClosePrice >= mean + AtrMultiplier * atr - atr * .1m && divergence < 0,
			candle.ClosePrice >= mean || rsi >= 50m, candle.ClosePrice <= mean || rsi <= 50m);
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
