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

/// <summary>Directional OHLCV pressure above its population band, confirmed by UTC-week VWAP and actual-fill ATR risk.</summary>
public class BuyingSellingVolumeStrategy : Strategy
{
	private readonly StrategyParam<int> _length;
	private readonly StrategyParam<decimal> _stdDev;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<decimal> _profitTargetLong;
	private readonly StrategyParam<decimal> _stopLossLong;
	private readonly StrategyParam<decimal> _profitTargetShort;
	private readonly StrategyParam<decimal> _stopLossShort;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average;
	private StandardDeviation _deviation;
	private AverageTrueRange _atr;
	private DateTime _week;
	private decimal _notional, _volume, _entryPrice, _filledPosition, _plannedAtr, _stopPrice, _targetPrice;

	/// <summary>Initializes the strategy parameters.</summary>
	public BuyingSellingVolumeStrategy()
	{
		_length = Param<int>(nameof(Length), 20).SetDisplay(nameof(Length), "Population window of absolute buying-minus-selling volume.", "Parameters");
		_stdDev = Param<decimal>(nameof(StdDev), 2m).SetDisplay(nameof(StdDev), "Positive population-deviation multiplier of volume pressure.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 14).SetDisplay(nameof(AtrLength), "Wilder ATR period used to freeze entry risk.", "Parameters");
		_profitTargetLong = Param<decimal>(nameof(ProfitTargetLong), 100m).SetDisplay(nameof(ProfitTargetLong), "Long profit distance as a percentage of entry-signal ATR.", "Parameters");
		_stopLossLong = Param<decimal>(nameof(StopLossLong), 1m).SetDisplay(nameof(StopLossLong), "Long stop distance as a percentage of entry-signal ATR.", "Parameters");
		_profitTargetShort = Param<decimal>(nameof(ProfitTargetShort), 100m).SetDisplay(nameof(ProfitTargetShort), "Short profit distance as a percentage of entry-signal ATR.", "Parameters");
		_stopLossShort = Param<decimal>(nameof(StopLossShort), 5m).SetDisplay(nameof(StopLossShort), "Short stop distance as a percentage of entry-signal ATR.", "Parameters");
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

	/// <summary>Population window of absolute buying-minus-selling volume.</summary>
	public int Length
	{
		get => _length.Value;
		set => _length.Value = value;
	}

	/// <summary>Positive population-deviation multiplier of volume pressure.</summary>
	public decimal StdDev
	{
		get => _stdDev.Value;
		set => _stdDev.Value = value;
	}

	/// <summary>Wilder ATR period used to freeze entry risk.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>Long profit distance as a percentage of entry-signal ATR.</summary>
	public decimal ProfitTargetLong
	{
		get => _profitTargetLong.Value;
		set => _profitTargetLong.Value = value;
	}

	/// <summary>Long stop distance as a percentage of entry-signal ATR.</summary>
	public decimal StopLossLong
	{
		get => _stopLossLong.Value;
		set => _stopLossLong.Value = value;
	}

	/// <summary>Short profit distance as a percentage of entry-signal ATR.</summary>
	public decimal ProfitTargetShort
	{
		get => _profitTargetShort.Value;
		set => _profitTargetShort.Value = value;
	}

	/// <summary>Short stop distance as a percentage of entry-signal ATR.</summary>
	public decimal StopLossShort
	{
		get => _stopLossShort.Value;
		set => _stopLossShort.Value = value;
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
		_atr = null;
		_week = default;
		_notional = _volume = _entryPrice = _filledPosition = _plannedAtr = _stopPrice = _targetPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || Length < 2 || StdDev <= 0m || AtrLength < 1 || ProfitTargetLong <= 0m || StopLossLong <= 0m || ProfitTargetShort <= 0m || StopLossShort <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = Length };
		_deviation = new() { Length = Length };
		_atr = new() { Length = AtrLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(CreateChartArea(), _average);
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
		var priceRange = candle.HighPrice - candle.LowPrice;
		var buying = priceRange > 0m ? candle.TotalVolume * (candle.ClosePrice - candle.LowPrice) / priceRange : candle.TotalVolume / 2m;
		var selling = candle.TotalVolume - buying;
		var pressure = Math.Abs(buying - selling);
		var mean = Read(_average, pressure, candle.OpenTime);
		var sd = Read(_deviation, pressure, candle.OpenTime);
		var atrValue = _atr.Process(new CandleIndicatorValue(_atr, candle));
		decimal? range = _atr.IsFormed ? atrValue.GetValue<decimal>() : null;
		var week = candle.OpenTime.StartOfWeek(DayOfWeek.Monday);
		if (week != _week)
		{
			_week = week;
			_notional = _volume = 0m;
		}
		_notional += (candle.HighPrice + candle.LowPrice + candle.ClosePrice) / 3m * candle.TotalVolume;
		_volume += candle.TotalVolume;
		if (mean is not decimal center || sd is not decimal spread || range is not decimal atr || !CanTrade())
			return;

		if (Position != 0m)
		{
			var stopped = Position > 0m ? candle.LowPrice <= _stopPrice : candle.HighPrice >= _stopPrice;
			var profitable = Position > 0m ? candle.HighPrice >= _targetPrice : candle.LowPrice <= _targetPrice;
			if (stopped || profitable)
			{
				MoveTo(0m);
				return;
			}
		}
		if (_volume <= 0m || atr <= 0m || pressure <= center + StdDev * spread)
			return;
		var vwap = _notional / _volume;
		if (buying > selling && candle.ClosePrice > vwap)
		{
			_plannedAtr = atr;
			MoveTo(Volume);
		}
		else if (selling > buying && candle.ClosePrice < vwap)
		{
			_plannedAtr = atr;
			MoveTo(-Volume);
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
		var side = Math.Sign(Position);
		var take = side > 0 ? ProfitTargetLong : ProfitTargetShort;
		var stop = side > 0 ? StopLossLong : StopLossShort;
		_stopPrice = _entryPrice - side * _plannedAtr * stop / 100m;
		_targetPrice = _entryPrice + side * _plannedAtr * take / 100m;
	}

}
