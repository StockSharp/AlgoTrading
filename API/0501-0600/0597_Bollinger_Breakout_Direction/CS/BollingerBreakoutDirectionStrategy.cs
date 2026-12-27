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

/// <summary>Bollinger Breakout Direction</summary>
public class BollingerBreakoutDirectionStrategy : Strategy
{
	private readonly StrategyParam<int> _bollingerLength;
	private readonly StrategyParam<decimal> _bollingerMultiplier;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<decimal> _rsiMidline;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private readonly StrategyParam<decimal> _rewardRiskRatio;
	private readonly StrategyParam<Sides?> _tradeDirection;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private decimal _entryPrice, _filledPosition, _stopPrice, _targetPrice;
	private SimpleMovingAverage _average;
	private StandardDeviation _deviation;
	private RelativeStrengthIndex _rsi;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerBreakoutDirectionStrategy()
	{
		_bollingerLength = Param<int>(nameof(BollingerLength), 20).SetDisplay(nameof(BollingerLength), "Population close window.", "Parameters");
		_bollingerMultiplier = Param<decimal>(nameof(BollingerMultiplier), 2m).SetDisplay(nameof(BollingerMultiplier), "Band multiplier.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "Wilder RSI window.", "Parameters");
		_rsiMidline = Param<decimal>(nameof(RsiMidline), 50m).SetDisplay(nameof(RsiMidline), "RSI breakout midline.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 1m).SetDisplay(nameof(StopLossPercent), "Fixed stop distance as a percent of actual entry.", "Parameters");
		_rewardRiskRatio = Param<decimal>(nameof(RewardRiskRatio), 2m).SetDisplay(nameof(RewardRiskRatio), "Profit distance divided by stop distance.", "Parameters");
		_tradeDirection = Param<Sides?>(nameof(TradeDirection), null).SetDisplay(nameof(TradeDirection), "Allowed entry side, or both when null.", "Parameters");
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

	/// <summary>Population close window.</summary>
	public int BollingerLength
	{
		get => _bollingerLength.Value;
		set => _bollingerLength.Value = value;
	}

	/// <summary>Band multiplier.</summary>
	public decimal BollingerMultiplier
	{
		get => _bollingerMultiplier.Value;
		set => _bollingerMultiplier.Value = value;
	}

	/// <summary>Wilder RSI window.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>RSI breakout midline.</summary>
	public decimal RsiMidline
	{
		get => _rsiMidline.Value;
		set => _rsiMidline.Value = value;
	}

	/// <summary>Fixed stop distance as a percent of actual entry.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <summary>Profit distance divided by stop distance.</summary>
	public decimal RewardRiskRatio
	{
		get => _rewardRiskRatio.Value;
		set => _rewardRiskRatio.Value = value;
	}

	/// <summary>Allowed entry side, or both when null.</summary>
	public Sides? TradeDirection
	{
		get => _tradeDirection.Value;
		set => _tradeDirection.Value = value;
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
		_entryPrice = _filledPosition = _stopPrice = _targetPrice = 0m;
		_average = null; _deviation = null; _rsi = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BollingerLength < 2 || BollingerMultiplier <= 0m || RsiLength < 1 || RsiMidline <= 0m || RsiMidline >= 100m || StopLossPercent <= 0m || RewardRiskRatio <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = BollingerLength }; _deviation = new() { Length = BollingerLength }; _rsi = new() { Length = RsiLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _average);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var mean = Read(_average, candle.ClosePrice, candle.OpenTime); var sd = Read(_deviation, candle.ClosePrice, candle.OpenTime);
		var rsi = Read(_rsi, candle.ClosePrice, candle.OpenTime); if (!CanTrade()) return;
		if (Position != 0m)
		{
			if (Position > 0m ? candle.LowPrice <= _stopPrice || candle.HighPrice >= _targetPrice : candle.HighPrice >= _stopPrice || candle.LowPrice <= _targetPrice) MoveTo(0m);
			return;
		}
		if (mean is not decimal center || sd is not decimal spread || rsi is not decimal oscillator) return;
		if (candle.ClosePrice > center + BollingerMultiplier * spread && oscillator > RsiMidline && TradeDirection is not Sides.Sell) MoveTo(Volume);
		else if (candle.ClosePrice < center - BollingerMultiplier * spread && oscillator < RsiMidline && TradeDirection is not Sides.Buy) MoveTo(-Volume);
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
		var distance = _entryPrice * StopLossPercent / 100m; var side = Math.Sign(Position);
		_stopPrice = _entryPrice - side * distance; _targetPrice = _entryPrice + side * distance * RewardRiskRatio;
	}

}
