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

/// <summary>Btc Chop Reversal strategy.</summary>
public class BtcChopReversalStrategy : Strategy
{
	private readonly StrategyParam<int> _pEmaPeriod;
	private readonly StrategyParam<int> _pAtrLength;
	private readonly StrategyParam<decimal> _pAtrMultiplier;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<int> _pRsiOverbought;
	private readonly StrategyParam<int> _pRsiOversold;
	private readonly StrategyParam<int> _pMacdFast;
	private readonly StrategyParam<int> _pMacdSlow;
	private readonly StrategyParam<int> _pMacdSignal;
	private readonly StrategyParam<decimal> _pTakeProfitPercent;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pVolumeLength;
	private readonly StrategyParam<decimal> _pSellSpikeMultiplier;
	private ExponentialMovingAverage _signal;
	private decimal? _previousHistogram;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private RelativeStrengthIndex _rsi;
	private SimpleMovingAverage _volume;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BtcChopReversalStrategy()
	{
		_pEmaPeriod = Param(nameof(EmaPeriod), 23).SetGreaterThanZero()
			.SetDisplay("EMA Period", "Length of EMA", "Indicators");
		_pAtrLength = Param(nameof(AtrLength), 55).SetGreaterThanZero()
			.SetDisplay("ATR Length", "ATR calculation length", "Indicators");
		_pAtrMultiplier = Param(nameof(AtrMultiplier), 4.4m).SetGreaterThanZero()
			.SetDisplay("ATR Multiplier", "Multiplier for ATR bands", "Indicators");
		_pRsiLength = Param(nameof(RsiLength), 9).SetGreaterThanZero()
			.SetDisplay("RSI Length", "Length for RSI", "Indicators");
		_pRsiOverbought = Param(nameof(RsiOverbought), 68).SetDisplay("RSI Overbought", "Overbought level for RSI", "Indicators");
		_pRsiOversold = Param(nameof(RsiOversold), 28).SetDisplay("RSI Oversold", "Oversold level for RSI", "Indicators");
		_pMacdFast = Param(nameof(MacdFast), 14).SetGreaterThanZero()
			.SetDisplay("MACD Fast", "Fast EMA length for MACD", "Indicators");
		_pMacdSlow = Param(nameof(MacdSlow), 44).SetGreaterThanZero()
			.SetDisplay("MACD Slow", "Slow EMA length for MACD", "Indicators");
		_pMacdSignal = Param(nameof(MacdSignal), 3).SetGreaterThanZero()
			.SetDisplay("MACD Signal", "Signal length for MACD", "Indicators");
		_pTakeProfitPercent = Param(nameof(TakeProfitPercent), 0.75m).SetGreaterThanZero()
			.SetDisplay("Take Profit (%)", "Take profit percent", "Risk");
		_pStopLossPercent = Param(nameof(StopLossPercent), 0.4m).SetGreaterThanZero()
			.SetDisplay("Stop Loss (%)", "Stop loss percent", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pVolumeLength = Param(nameof(VolumeLength), 16).SetDisplay("Volume Length", "Volume Length", "Strategy");
		_pSellSpikeMultiplier = Param(nameof(SellSpikeMultiplier), 1.5m).SetDisplay("Sell Spike Multiplier", "Sell Spike Multiplier", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Ema Period.</summary>
	public int EmaPeriod
	{
		get => _pEmaPeriod.Value;
		set => _pEmaPeriod.Value = value;
	}

	/// <summary>Atr Length.</summary>
	public int AtrLength
	{
		get => _pAtrLength.Value;
		set => _pAtrLength.Value = value;
	}

	/// <summary>Atr Multiplier.</summary>
	public decimal AtrMultiplier
	{
		get => _pAtrMultiplier.Value;
		set => _pAtrMultiplier.Value = value;
	}

	/// <summary>Rsi Length.</summary>
	public int RsiLength
	{
		get => _pRsiLength.Value;
		set => _pRsiLength.Value = value;
	}

	/// <summary>Rsi Overbought.</summary>
	public int RsiOverbought
	{
		get => _pRsiOverbought.Value;
		set => _pRsiOverbought.Value = value;
	}

	/// <summary>Rsi Oversold.</summary>
	public int RsiOversold
	{
		get => _pRsiOversold.Value;
		set => _pRsiOversold.Value = value;
	}

	/// <summary>Macd Fast.</summary>
	public int MacdFast
	{
		get => _pMacdFast.Value;
		set => _pMacdFast.Value = value;
	}

	/// <summary>Macd Slow.</summary>
	public int MacdSlow
	{
		get => _pMacdSlow.Value;
		set => _pMacdSlow.Value = value;
	}

	/// <summary>Macd Signal.</summary>
	public int MacdSignal
	{
		get => _pMacdSignal.Value;
		set => _pMacdSignal.Value = value;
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

	/// <summary>Volume Length.</summary>
	public int VolumeLength
	{
		get => _pVolumeLength.Value;
		set => _pVolumeLength.Value = value;
	}

	/// <summary>Sell Spike Multiplier.</summary>
	public decimal SellSpikeMultiplier
	{
		get => _pSellSpikeMultiplier.Value;
		set => _pSellSpikeMultiplier.Value = value;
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
		_previousHistogram = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_ema = new ExponentialMovingAverage { Length = EmaPeriod };
		_atr = new AverageTrueRange { Length = AtrLength };
		_rsi = new RelativeStrengthIndex { Length = RsiLength };
		_volume = new SimpleMovingAverage { Length = VolumeLength };
		_fast = new ExponentialMovingAverage { Length = MacdFast };
		_slow = new ExponentialMovingAverage { Length = MacdSlow };
		_signal = new ExponentialMovingAverage { Length = MacdSignal };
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
		var ema = CandleValue(_ema, candle);
		var atr = CandleValue(_atr, candle);
		var rsi = CandleValue(_rsi, candle);
		var volume = NumberValue(_volume, candle.TotalVolume, candle.OpenTime);
		var fast = CandleValue(_fast, candle);
		var slow = CandleValue(_slow, candle);
		var macdIsFormed = _fast.IsFormed && _slow.IsFormed;
		var macd = fast - slow;
		var signal = macdIsFormed ? NumberValue(_signal, macd, candle.OpenTime) : 0m;
		var previous = _previousHistogram;
		var histogram = macd - signal;
		_previousHistogram = _signal.IsFormed ? histogram : null;
		if (!_ema.IsFormed || !_atr.IsFormed || !_rsi.IsFormed || !_volume.IsFormed || !_fast.IsFormed || !_slow.IsFormed)
			return;
		if (previous is null || !_signal.IsFormed)
			return;
		var range = candle.HighPrice - candle.LowPrice;
		var sellPressure = range == 0m ? 0m : candle.TotalVolume * (candle.HighPrice - candle.ClosePrice) / range;
		var isBuy = candle.LowPrice < ema - atr * AtrMultiplier && rsi < RsiOversold && histogram > previous && candle.ClosePrice > candle.OpenPrice && sellPressure <= volume * SellSpikeMultiplier;
		var isSell = candle.HighPrice > ema + atr * AtrMultiplier && rsi > RsiOverbought && histogram < previous && candle.ClosePrice < candle.OpenPrice;
		if (!CanTrade)
			return;
		if (isBuy && Position <= 0m)
			ApplyTarget(Volume);
		else if (isSell && Position >= 0m)
			ApplyTarget(-Volume);
	}

}
