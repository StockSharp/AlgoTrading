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

/// <summary>Long-only band dips above an EMA trend with frozen actual-entry ATR risk and an activated middle-band exit.</summary>
public class BollingerBandsEnhancedStrategy : Strategy
{
	private readonly StrategyParam<int> _bollingerPeriod;
	private readonly StrategyParam<decimal> _bollingerMultiplier;
	private readonly StrategyParam<int> _emaPeriod;
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<decimal> _stopAtr;
	private readonly StrategyParam<decimal> _trailAtr;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average;
	private StandardDeviation _deviation;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private decimal _entryPrice, _filledPosition, _plannedAtr, _stopPrice, _activationPrice;
	private bool _isTrailActive;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerBandsEnhancedStrategy()
	{
		_bollingerPeriod = Param<int>(nameof(BollingerPeriod), 20).SetDisplay(nameof(BollingerPeriod), "Population close band length.", "Parameters");
		_bollingerMultiplier = Param<decimal>(nameof(BollingerMultiplier), 2m).SetDisplay(nameof(BollingerMultiplier), "Positive population-deviation band multiplier.", "Parameters");
		_emaPeriod = Param<int>(nameof(EmaPeriod), 200).SetDisplay(nameof(EmaPeriod), "Close EMA period for the low-price trend filter.", "Parameters");
		_atrPeriod = Param<int>(nameof(AtrPeriod), 14).SetDisplay(nameof(AtrPeriod), "Wilder ATR period used to freeze entry risk.", "Parameters");
		_stopAtr = Param<decimal>(nameof(StopAtr), 1.75m).SetDisplay(nameof(StopAtr), "Positive entry-ATR distance below the actual filled price.", "Parameters");
		_trailAtr = Param<decimal>(nameof(TrailAtr), 2.25m).SetDisplay(nameof(TrailAtr), "Entry-ATR rise required before the following bar may use the middle-band exit.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var current = Position;
			if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition))
			{
				_entryPrice = trade.Trade.Price;
				ResetEntryLevels();
			}
			else if (Math.Abs(current) > Math.Abs(_filledPosition))
			{
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
				ResetEntryLevels();
			}
			_filledPosition = current;
		};
	}

	/// <summary>Population close band length.</summary>
	public int BollingerPeriod
	{
		get => _bollingerPeriod.Value;
		set => _bollingerPeriod.Value = value;
	}

	/// <summary>Positive population-deviation band multiplier.</summary>
	public decimal BollingerMultiplier
	{
		get => _bollingerMultiplier.Value;
		set => _bollingerMultiplier.Value = value;
	}

	/// <summary>Close EMA period for the low-price trend filter.</summary>
	public int EmaPeriod
	{
		get => _emaPeriod.Value;
		set => _emaPeriod.Value = value;
	}

	/// <summary>Wilder ATR period used to freeze entry risk.</summary>
	public int AtrPeriod
	{
		get => _atrPeriod.Value;
		set => _atrPeriod.Value = value;
	}

	/// <summary>Positive entry-ATR distance below the actual filled price.</summary>
	public decimal StopAtr
	{
		get => _stopAtr.Value;
		set => _stopAtr.Value = value;
	}

	/// <summary>Entry-ATR rise required before the following bar may use the middle-band exit.</summary>
	public decimal TrailAtr
	{
		get => _trailAtr.Value;
		set => _trailAtr.Value = value;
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
		_average = null;
		_deviation = null;
		_ema = null;
		_atr = null;
		_entryPrice = _filledPosition = _plannedAtr = _stopPrice = _activationPrice = 0m;
		_isTrailActive = false;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BollingerPeriod < 2 || BollingerMultiplier <= 0m || EmaPeriod < 1 || AtrPeriod < 1 || StopAtr <= 0m || TrailAtr <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = BollingerPeriod };
		_deviation = new() { Length = BollingerPeriod };
		_ema = new() { Length = EmaPeriod };
		_atr = new() { Length = AtrPeriod };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _average);
			Plot(area, _ema);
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
		var mean = Read(_average, candle.ClosePrice, candle.OpenTime);
		var sd = Read(_deviation, candle.ClosePrice, candle.OpenTime);
		var ema = Read(_ema, candle.ClosePrice, candle.OpenTime);
		var atrValue = _atr.Process(new CandleIndicatorValue(_atr, candle));
		decimal? range = _atr.IsFormed ? atrValue.GetValue<decimal>() : null;
		if (mean is not decimal center || sd is not decimal spread || ema is not decimal trend || range is not decimal atr || !CanTrade())
			return;

		if (Position > 0m)
		{
			if (candle.LowPrice <= _stopPrice || _isTrailActive && candle.ClosePrice < center)
			{
				MoveTo(0m);
				return;
			}
			if (candle.HighPrice >= _activationPrice)
				_isTrailActive = true;
			return;
		}
		if (Position == 0m && atr > 0m && candle.LowPrice > trend && candle.LowPrice <= center - BollingerMultiplier * spread)
		{
			_plannedAtr = atr;
			MoveTo(Volume);
		}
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

	private void ResetEntryLevels()
	{
		_stopPrice = _entryPrice - _plannedAtr * StopAtr;
		_activationPrice = _entryPrice + _plannedAtr * TrailAtr;
		_isTrailActive = false;
	}

}
