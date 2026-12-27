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

/// <summary>Long-only EMA entries with a frozen band risk, tightening EMA stop and post-profit re-entry block.</summary>
public class BuyOnlyEmaBbStrategy : Strategy
{
	private readonly StrategyParam<int> _emaLength;
	private readonly StrategyParam<decimal> _bandDeviation;
	private readonly StrategyParam<decimal> _rewardRiskRatio;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _ema;
	private StandardDeviation _deviation;
	private decimal _entryPrice, _filledPosition, _initialStop, _stopPrice, _targetPrice;
	private bool _isBlocked, _isTrailActive;

	/// <summary>Initializes the strategy parameters.</summary>
	public BuyOnlyEmaBbStrategy()
	{
		_emaLength = Param<int>(nameof(EmaLength), 40).SetDisplay(nameof(EmaLength), "Close EMA and population-deviation window length.", "Parameters");
		_bandDeviation = Param<decimal>(nameof(BandDeviation), 0.7m).SetDisplay(nameof(BandDeviation), "Population-deviation distance on either side of the EMA.", "Parameters");
		_rewardRiskRatio = Param<decimal>(nameof(RewardRiskRatio), 3m).SetDisplay(nameof(RewardRiskRatio), "Profit distance as a positive multiple of actual entry-to-initial-stop risk.", "Parameters");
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

	/// <summary>Close EMA and population-deviation window length.</summary>
	public int EmaLength
	{
		get => _emaLength.Value;
		set => _emaLength.Value = value;
	}

	/// <summary>Population-deviation distance on either side of the EMA.</summary>
	public decimal BandDeviation
	{
		get => _bandDeviation.Value;
		set => _bandDeviation.Value = value;
	}

	/// <summary>Profit distance as a positive multiple of actual entry-to-initial-stop risk.</summary>
	public decimal RewardRiskRatio
	{
		get => _rewardRiskRatio.Value;
		set => _rewardRiskRatio.Value = value;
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
		_deviation = null;
		_entryPrice = _filledPosition = _initialStop = _stopPrice = _targetPrice = 0m;
		_isBlocked = _isTrailActive = false;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || EmaLength < 2 || BandDeviation <= 0m || RewardRiskRatio <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_ema = new() { Length = EmaLength };
		_deviation = new() { Length = EmaLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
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
		var ema = Read(_ema, candle.ClosePrice, candle.OpenTime);
		var sd = Read(_deviation, candle.ClosePrice, candle.OpenTime);
		if (ema is not decimal average || sd is not decimal spread || !CanTrade())
			return;

		if (_isBlocked && candle.ClosePrice < average)
			_isBlocked = false;
		if (Position > 0m)
		{
			// Risk known before this bar takes priority when both extremes cross a level.
			if (candle.LowPrice <= _stopPrice)
			{
				MoveTo(0m);
				return;
			}
			if (candle.HighPrice >= _targetPrice)
			{
				_isBlocked = true;
				MoveTo(0m);
				return;
			}
			if (candle.ClosePrice > average + BandDeviation * spread)
				_isTrailActive = true;
			if (_isTrailActive)
				_stopPrice = Math.Max(_stopPrice, average);
			return;
		}
		if (Position == 0m && !_isBlocked && spread > 0m && candle.ClosePrice > average)
		{
			_initialStop = average - BandDeviation * spread;
			_isTrailActive = false;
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
		_stopPrice = _initialStop;
		_targetPrice = _entryPrice + RewardRiskRatio * Math.Max(0m, _entryPrice - _initialStop);
	}

}
