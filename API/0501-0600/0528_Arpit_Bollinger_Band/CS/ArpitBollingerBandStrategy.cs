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

/// <summary>Arpit Bollinger Band strategy.</summary>
public class ArpitBollingerBandStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBollingerLength;
	private readonly StrategyParam<decimal> _pBollingerMultiplier;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pStopBufferPercent;
	private readonly StrategyParam<decimal> _pRewardRatio;
	private readonly Queue<(decimal high, decimal low, decimal close, decimal lower, decimal upper)> _bars = new();
	private decimal _entryStop;
	private ExponentialMovingAverage _mean;
	private StandardDeviation _deviation;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ArpitBollingerBandStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pBollingerLength = Param(nameof(BollingerLength), 20).SetGreaterThanZero()
			.SetDisplay("Length", "Bollinger Bands length", "Bollinger");
		_pBollingerMultiplier = Param(nameof(BollingerMultiplier), 1.5m).SetGreaterThanZero()
			.SetDisplay("Multiplier", "StdDev multiplier", "Bollinger");
		_pCooldownBars = Param(nameof(CooldownBars), 350).SetDisplay("Cooldown Bars", "Bars between trades", "Trading");
		_pStopBufferPercent = Param(nameof(StopBufferPercent), 5m).SetDisplay("Stop Buffer Percent", "Stop Buffer Percent", "Strategy");
		_pRewardRatio = Param(nameof(RewardRatio), 2m).SetDisplay("Reward Ratio", "Reward Ratio", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Bollinger Length.</summary>
	public int BollingerLength
	{
		get => _pBollingerLength.Value;
		set => _pBollingerLength.Value = value;
	}

	/// <summary>Bollinger Multiplier.</summary>
	public decimal BollingerMultiplier
	{
		get => _pBollingerMultiplier.Value;
		set => _pBollingerMultiplier.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Stop Buffer Percent.</summary>
	public decimal StopBufferPercent
	{
		get => _pStopBufferPercent.Value;
		set => _pStopBufferPercent.Value = value;
	}

	/// <summary>Reward Ratio.</summary>
	public decimal RewardRatio
	{
		get => _pRewardRatio.Value;
		set => _pRewardRatio.Value = value;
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
		_fillPosition = _entryPrice = 0m;
		_lastTime = default;
		_pendingOrder = null;
		_cooldown = 0;
		_barIndex = -1;
		_entryIndex = -1;
		_peak = 0m;
		_bars.Clear();
		_entryStop = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new ExponentialMovingAverage { Length = BollingerLength };
		_deviation = new StandardDeviation { Length = BollingerLength };

		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _mean);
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

	private void RecordFill(MyTrade fill)
	{
		var change = fill.Order.Side == Sides.Buy ? fill.Trade.Volume : -fill.Trade.Volume;
		if (_fillPosition == 0m || Math.Sign(_fillPosition) == Math.Sign(change))
			_entryPrice = (_entryPrice * Math.Abs(_fillPosition) + fill.Trade.Price * Math.Abs(change)) / (Math.Abs(_fillPosition) + Math.Abs(change));
		else if (Math.Abs(change) > Math.Abs(_fillPosition))
			_entryPrice = fill.Trade.Price;
		_fillPosition += change;
		if (_fillPosition == 0m)
			_entryPrice = 0m;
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_barIndex++;
		var mean = CandleValue(_mean, candle);
		var deviation = CandleValue(_deviation, candle);

		if (!_mean.IsFormed || !_deviation.IsFormed)
			return;
		var width = deviation * BollingerMultiplier;
		var previous = _bars.Count >= 2 ? _bars.Peek() : default;
		var hasPrevious = _bars.Count >= 2;
		_bars.Enqueue((candle.HighPrice, candle.LowPrice, candle.ClosePrice, mean - width, mean + width));
		if (_bars.Count > 2)
			_bars.Dequeue();
		if (!hasPrevious)
			return;
		var isBuy = previous.close < previous.lower && candle.HighPrice > previous.high;
		var isSell = previous.close > previous.upper && candle.LowPrice < previous.low;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		else if (Position < 0m)
			_peak = Math.Min(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (candle.ClosePrice <= _entryStop || candle.ClosePrice >= _entryPrice + Math.Abs(_entryPrice - _entryStop) * RewardRatio || expired))
			target = 0m;
		if (Position < 0m && (candle.ClosePrice >= _entryStop || candle.ClosePrice <= _entryPrice - Math.Abs(_entryPrice - _entryStop) * RewardRatio || expired))
			target = 0m;
		if (canEnter && Position == 0m)
		{
			if (isBuy && Position <= 0m)
				target = Volume;
			else if (isSell && Position >= 0m)
				target = -Volume;
		}
		if (target is decimal next && next != Position)
		{
			ApplyTarget(next);
			if (next != 0m)
			{
				_entryIndex = _barIndex;
				_peak = candle.ClosePrice;
				var buffer = (candle.HighPrice - candle.LowPrice) * StopBufferPercent / 100m;
				_entryStop = next > 0m ? candle.LowPrice - buffer : candle.HighPrice + buffer;
			}
			_cooldown = CooldownBars;
		}
	}

}
