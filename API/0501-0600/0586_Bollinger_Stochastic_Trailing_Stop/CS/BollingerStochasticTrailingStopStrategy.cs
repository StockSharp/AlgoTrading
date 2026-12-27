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

/// <summary>Bollinger and smoothed stochastic entries with actual-fill ATR trails checked before their next update.</summary>
public class BollingerStochasticTrailingStopStrategy : Strategy
{
	private readonly StrategyParam<int> _bollingerLength;
	private readonly StrategyParam<decimal> _bollingerMultiplier;
	private readonly StrategyParam<int> _stochasticLength;
	private readonly StrategyParam<int> _stochasticSmoothing;
	private readonly StrategyParam<decimal> _oversold;
	private readonly StrategyParam<decimal> _overbought;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<decimal> _atrMultiplier;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average, _stochastic;
	private StandardDeviation _deviation;
	private AverageTrueRange _atr;
	private readonly Queue<(decimal high, decimal low)> _prices = new();
	private decimal _entryPrice, _filledPosition, _plannedDistance, _extreme, _stopPrice;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerStochasticTrailingStopStrategy()
	{
		_bollingerLength = Param<int>(nameof(BollingerLength), 20).SetDisplay(nameof(BollingerLength), "Population close band length.", "Parameters");
		_bollingerMultiplier = Param<decimal>(nameof(BollingerMultiplier), 2m).SetDisplay(nameof(BollingerMultiplier), "Positive population-deviation band multiplier.", "Parameters");
		_stochasticLength = Param<int>(nameof(StochasticLength), 14).SetDisplay(nameof(StochasticLength), "High-low window for raw stochastic K.", "Parameters");
		_stochasticSmoothing = Param<int>(nameof(StochasticSmoothing), 3).SetDisplay(nameof(StochasticSmoothing), "Simple average period of stochastic K.", "Parameters");
		_oversold = Param<decimal>(nameof(Oversold), 20m).SetDisplay(nameof(Oversold), "Exclusive stochastic upper bound for a long entry.", "Parameters");
		_overbought = Param<decimal>(nameof(Overbought), 80m).SetDisplay(nameof(Overbought), "Exclusive stochastic lower bound for a short entry.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 14).SetDisplay(nameof(AtrLength), "Wilder ATR period.", "Parameters");
		_atrMultiplier = Param<decimal>(nameof(AtrMultiplier), 1.5m).SetDisplay(nameof(AtrMultiplier), "Positive ATR distance for the monotonic close-based trail.", "Parameters");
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
	public int BollingerLength
	{
		get => _bollingerLength.Value;
		set => _bollingerLength.Value = value;
	}

	/// <summary>Positive population-deviation band multiplier.</summary>
	public decimal BollingerMultiplier
	{
		get => _bollingerMultiplier.Value;
		set => _bollingerMultiplier.Value = value;
	}

	/// <summary>High-low window for raw stochastic K.</summary>
	public int StochasticLength
	{
		get => _stochasticLength.Value;
		set => _stochasticLength.Value = value;
	}

	/// <summary>Simple average period of stochastic K.</summary>
	public int StochasticSmoothing
	{
		get => _stochasticSmoothing.Value;
		set => _stochasticSmoothing.Value = value;
	}

	/// <summary>Exclusive stochastic upper bound for a long entry.</summary>
	public decimal Oversold
	{
		get => _oversold.Value;
		set => _oversold.Value = value;
	}

	/// <summary>Exclusive stochastic lower bound for a short entry.</summary>
	public decimal Overbought
	{
		get => _overbought.Value;
		set => _overbought.Value = value;
	}

	/// <summary>Wilder ATR period.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>Positive ATR distance for the monotonic close-based trail.</summary>
	public decimal AtrMultiplier
	{
		get => _atrMultiplier.Value;
		set => _atrMultiplier.Value = value;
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
		_average = _stochastic = null;
		_deviation = null;
		_atr = null;
		_prices.Clear();
		_entryPrice = _filledPosition = _plannedDistance = _extreme = _stopPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BollingerLength < 2 || BollingerMultiplier <= 0m || StochasticLength < 1 || StochasticSmoothing < 1 || Oversold < 0m || Overbought > 100m || Oversold >= Overbought || AtrLength < 1 || AtrMultiplier <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = BollingerLength };
		_deviation = new() { Length = BollingerLength };
		_stochastic = new() { Length = StochasticSmoothing };
		_atr = new() { Length = AtrLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _average);
			Plot(CreateChartArea(), _stochastic);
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
		var atrValue = _atr.Process(new CandleIndicatorValue(_atr, candle));
		decimal? range = _atr.IsFormed ? atrValue.GetValue<decimal>() : null;
		_prices.Enqueue((candle.HighPrice, candle.LowPrice));
		while (_prices.Count > StochasticLength)
			_prices.Dequeue();
		decimal? stochastic = null;
		if (_prices.Count == StochasticLength)
		{
			var high = _prices.Max(v => v.high);
			var low = _prices.Min(v => v.low);
			var raw = high == low ? 50m : 100m * (candle.ClosePrice - low) / (high - low);
			stochastic = Read(_stochastic, raw, candle.OpenTime);
		}
		if (mean is not decimal center || sd is not decimal spread || range is not decimal atr || stochastic is not decimal k || !CanTrade())
			return;

		if (Position != 0m)
		{
			var side = Math.Sign(Position);
			if (side > 0 ? candle.ClosePrice <= _stopPrice : candle.ClosePrice >= _stopPrice)
			{
				MoveTo(0m);
				return;
			}
			_extreme = side > 0 ? Math.Max(_extreme, candle.ClosePrice) : Math.Min(_extreme, candle.ClosePrice);
			var candidate = _extreme - side * atr * AtrMultiplier;
			_stopPrice = side > 0 ? Math.Max(_stopPrice, candidate) : Math.Min(_stopPrice, candidate);
			return;
		}
		if (atr <= 0m)
			return;
		if (candle.ClosePrice < center - BollingerMultiplier * spread && k < Oversold)
		{
			_plannedDistance = atr * AtrMultiplier;
			MoveTo(Volume);
		}
		else if (candle.ClosePrice > center + BollingerMultiplier * spread && k > Overbought)
		{
			_plannedDistance = atr * AtrMultiplier;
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
		_extreme = _entryPrice;
		_stopPrice = _entryPrice - Math.Sign(Position) * _plannedDistance;
	}

}
