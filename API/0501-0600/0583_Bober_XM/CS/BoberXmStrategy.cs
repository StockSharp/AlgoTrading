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

/// <summary>Keltner breakouts confirmed by WMA and Wilder ADX, with OBV-mean exits and percentage protection.</summary>
public class BoberXmStrategy : Strategy
{
	private readonly StrategyParam<int> _emaPeriod;
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<decimal> _keltnerMultiplier;
	private readonly StrategyParam<int> _wmaPeriod;
	private readonly StrategyParam<int> _obvMaPeriod;
	private readonly StrategyParam<int> _adxPeriod;
	private readonly StrategyParam<decimal> _adxThreshold;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private WeightedMovingAverage _wma;
	private OnBalanceVolume _obv;
	private SimpleMovingAverage _obvAverage;
	private AverageDirectionalIndex _adx;

	/// <summary>Initializes the strategy parameters.</summary>
	public BoberXmStrategy()
	{
		_emaPeriod = Param<int>(nameof(EmaPeriod), 20).SetDisplay(nameof(EmaPeriod), "Close EMA period for the Keltner center.", "Parameters");
		_atrPeriod = Param<int>(nameof(AtrPeriod), 10).SetDisplay(nameof(AtrPeriod), "Wilder ATR period for the channel width.", "Parameters");
		_keltnerMultiplier = Param<decimal>(nameof(KeltnerMultiplier), 1.5m).SetDisplay(nameof(KeltnerMultiplier), "Positive ATR channel-width multiplier.", "Parameters");
		_wmaPeriod = Param<int>(nameof(WmaPeriod), 15).SetDisplay(nameof(WmaPeriod), "Weighted close average confirmation period.", "Parameters");
		_obvMaPeriod = Param<int>(nameof(ObvMaPeriod), 22).SetDisplay(nameof(ObvMaPeriod), "Current-inclusive simple average period of OBV.", "Parameters");
		_adxPeriod = Param<int>(nameof(AdxPeriod), 60).SetDisplay(nameof(AdxPeriod), "Wilder directional index and ADX smoothing period.", "Parameters");
		_adxThreshold = Param<decimal>(nameof(AdxThreshold), 35m).SetDisplay(nameof(AdxThreshold), "Exclusive minimum ADX for entries and OBV exits.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 2m).SetDisplay(nameof(StopLossPercent), "Native actual-entry stop percentage; zero disables it.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Close EMA period for the Keltner center.</summary>
	public int EmaPeriod
	{
		get => _emaPeriod.Value;
		set => _emaPeriod.Value = value;
	}

	/// <summary>Wilder ATR period for the channel width.</summary>
	public int AtrPeriod
	{
		get => _atrPeriod.Value;
		set => _atrPeriod.Value = value;
	}

	/// <summary>Positive ATR channel-width multiplier.</summary>
	public decimal KeltnerMultiplier
	{
		get => _keltnerMultiplier.Value;
		set => _keltnerMultiplier.Value = value;
	}

	/// <summary>Weighted close average confirmation period.</summary>
	public int WmaPeriod
	{
		get => _wmaPeriod.Value;
		set => _wmaPeriod.Value = value;
	}

	/// <summary>Current-inclusive simple average period of OBV.</summary>
	public int ObvMaPeriod
	{
		get => _obvMaPeriod.Value;
		set => _obvMaPeriod.Value = value;
	}

	/// <summary>Wilder directional index and ADX smoothing period.</summary>
	public int AdxPeriod
	{
		get => _adxPeriod.Value;
		set => _adxPeriod.Value = value;
	}

	/// <summary>Exclusive minimum ADX for entries and OBV exits.</summary>
	public decimal AdxThreshold
	{
		get => _adxThreshold.Value;
		set => _adxThreshold.Value = value;
	}

	/// <summary>Native actual-entry stop percentage; zero disables it.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_ema = null;
		_atr = null;
		_wma = null;
		_obv = null;
		_obvAverage = null;
		_adx = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || EmaPeriod < 1 || AtrPeriod < 1 || KeltnerMultiplier <= 0m || WmaPeriod < 1 || ObvMaPeriod < 1 || AdxPeriod < 1 || AdxThreshold < 0m || AdxThreshold > 100m || StopLossPercent < 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_ema = new() { Length = EmaPeriod };
		_atr = new() { Length = AtrPeriod };
		_wma = new() { Length = WmaPeriod };
		_obv = new();
		_obvAverage = new() { Length = ObvMaPeriod };
		_adx = new() { Length = AdxPeriod };
		base.OnStarted2(time);
		StartProtection(new Unit(), StopLossPercent > 0m ? StopLossPercent.Percents() : new Unit(), useMarketOrders: true);
		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _ema);
			Plot(area, _wma);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var mean = Read(_ema, candle.ClosePrice, candle.OpenTime);
		var weighted = Read(_wma, candle.ClosePrice, candle.OpenTime);
		var atrValue = _atr.Process(new CandleIndicatorValue(_atr, candle));
		decimal? range = _atr.IsFormed ? atrValue.GetValue<decimal>() : null;
		var obv = _obv.Process(new CandleIndicatorValue(_obv, candle)).GetValue<decimal>();
		var obvMean = Read(_obvAverage, obv, candle.OpenTime);
		var trend = ((IAverageDirectionalIndexValue)_adx.Process(new CandleIndicatorValue(_adx, candle))).MovingAverage;
		if (mean is not decimal center || weighted is not decimal average || range is not decimal width
			|| obvMean is not decimal volumeMean || !_adx.IsFormed || trend is not decimal adx || adx <= AdxThreshold || !CanTrade())
			return;

		if (Position > 0m && obv < volumeMean || Position < 0m && obv > volumeMean)
		{
			MoveTo(0m);
			return;
		}
		if (candle.ClosePrice > center + KeltnerMultiplier * width && candle.ClosePrice > average)
			MoveTo(Volume);
		else if (candle.ClosePrice < center - KeltnerMultiplier * width && candle.ClosePrice < average)
			MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed ? result.GetValue<decimal>() : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

}
