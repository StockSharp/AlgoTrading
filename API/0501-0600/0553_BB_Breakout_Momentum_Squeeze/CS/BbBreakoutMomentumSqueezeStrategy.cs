namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>BB Breakout Momentum Squeeze strategy.</summary>
public class BbBreakoutMomentumSqueezeStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBbLength;
	private readonly StrategyParam<decimal> _pBbMultiplier;
	private readonly StrategyParam<decimal> _pThreshold;
	private readonly StrategyParam<int> _pSqueezeLength;
	private readonly StrategyParam<decimal> _pSqueezeBbMultiplier;
	private readonly StrategyParam<decimal> _pKcMultiplier;
	private readonly StrategyParam<int> _pAtrLength;
	private readonly StrategyParam<decimal> _pAtrMultiplier;
	private readonly StrategyParam<decimal> _pRrRatio;
	private SimpleMovingAverage _bullPositive, _bullTotal, _bearPositive, _bearTotal, _stopLow, _stopHigh;
	private decimal? _previousBull, _previousBear;
	private decimal _entryStop;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private SimpleMovingAverage _squeezeMean;
	private StandardDeviation _squeezeDeviation;
	private ExponentialMovingAverage _kc;
	private AverageTrueRange _kcAtr;
	private AverageTrueRange _atr;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BbBreakoutMomentumSqueezeStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pBbLength = Param(nameof(BbLength), 14).SetGreaterThanZero()
		.SetDisplay("BB Breakout Length", "Length for Bollinger breakout calculation", "BB Breakout")

		.SetOptimize(10, 30, 2);
		_pBbMultiplier = Param(nameof(BbMultiplier), 1.0m).SetDisplay("BB Breakout Mult", "Bollinger breakout multiplier", "BB Breakout");
		_pThreshold = Param(nameof(Threshold), 50m).SetRange(0m, 100m)
		.SetDisplay("Threshold", "Middle line threshold", "BB Breakout");
		_pSqueezeLength = Param(nameof(SqueezeLength), 20).SetGreaterThanZero()
		.SetDisplay("Squeeze Length", "Length for squeeze calculation", "Squeeze");
		_pSqueezeBbMultiplier = Param(nameof(SqueezeBbMultiplier), 2.0m).SetDisplay("Bollinger Mult", "Bollinger Band std multiplier for squeeze", "Squeeze");
		_pKcMultiplier = Param(nameof(KcMultiplier), 2.0m).SetDisplay("Keltner Mult", "Keltner Channel multiplier", "Squeeze");
		_pAtrLength = Param(nameof(AtrLength), 30).SetGreaterThanZero()
		.SetDisplay("ATR Length", "ATR calculation length", "ATR");
		_pAtrMultiplier = Param(nameof(AtrMultiplier), 1.4m).SetDisplay("ATR Multiplier", "ATR stop multiplier", "ATR");
		_pRrRatio = Param(nameof(RrRatio), 1.5m).SetDisplay("RR Ratio", "Risk reward ratio", "Risk");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Bb Length.</summary>
	public int BbLength
	{
		get => _pBbLength.Value;
		set => _pBbLength.Value = value;
	}

	/// <summary>Bb Multiplier.</summary>
	public decimal BbMultiplier
	{
		get => _pBbMultiplier.Value;
		set => _pBbMultiplier.Value = value;
	}

	/// <summary>Threshold.</summary>
	public decimal Threshold
	{
		get => _pThreshold.Value;
		set => _pThreshold.Value = value;
	}

	/// <summary>Squeeze Length.</summary>
	public int SqueezeLength
	{
		get => _pSqueezeLength.Value;
		set => _pSqueezeLength.Value = value;
	}

	/// <summary>Squeeze Bb Multiplier.</summary>
	public decimal SqueezeBbMultiplier
	{
		get => _pSqueezeBbMultiplier.Value;
		set => _pSqueezeBbMultiplier.Value = value;
	}

	/// <summary>Kc Multiplier.</summary>
	public decimal KcMultiplier
	{
		get => _pKcMultiplier.Value;
		set => _pKcMultiplier.Value = value;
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

	/// <summary>Rr Ratio.</summary>
	public decimal RrRatio
	{
		get => _pRrRatio.Value;
		set => _pRrRatio.Value = value;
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
		_previousBull = _previousBear = null;
		_entryStop = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new SimpleMovingAverage { Length = BbLength };
		_deviation = new StandardDeviation { Length = BbLength };
		_squeezeMean = new SimpleMovingAverage { Length = SqueezeLength };
		_squeezeDeviation = new StandardDeviation { Length = SqueezeLength };
		_kc = new ExponentialMovingAverage { Length = SqueezeLength };
		_kcAtr = new AverageTrueRange { Length = SqueezeLength };
		_atr = new AverageTrueRange { Length = AtrLength };
		_bullPositive = new SimpleMovingAverage { Length = BbLength };
		_bullTotal = new SimpleMovingAverage { Length = BbLength };
		_bearPositive = new SimpleMovingAverage { Length = BbLength };
		_bearTotal = new SimpleMovingAverage { Length = BbLength };
		_stopLow = new SimpleMovingAverage { Length = 3 };
		_stopHigh = new SimpleMovingAverage { Length = 3 };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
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
		var mean = CandleValue(_mean, candle);
		var deviation = CandleValue(_deviation, candle);
		var squeezeMean = CandleValue(_squeezeMean, candle);
		var squeezeDeviation = CandleValue(_squeezeDeviation, candle);
		var kc = CandleValue(_kc, candle);
		var kcAtr = CandleValue(_kcAtr, candle);
		var atr = CandleValue(_atr, candle);
		var bull = 0m;
		var bear = 0m;
		if (_mean.IsFormed)
		{
			var up = candle.ClosePrice - mean - deviation * BbMultiplier;
			var down = mean - deviation * BbMultiplier - candle.ClosePrice;
			var upPositive = NumberValue(_bullPositive, Math.Max(0m, up), candle.OpenTime);
			var upTotal = NumberValue(_bullTotal, Math.Abs(up), candle.OpenTime);
			var downPositive = NumberValue(_bearPositive, Math.Max(0m, down), candle.OpenTime);
			var downTotal = NumberValue(_bearTotal, Math.Abs(down), candle.OpenTime);
			bull = upTotal == 0m ? 0m : 100m * upPositive / upTotal;
			bear = downTotal == 0m ? 0m : 100m * downPositive / downTotal;
		}
		var stopLow = _atr.IsFormed ? NumberValue(_stopLow, candle.ClosePrice - atr * AtrMultiplier, candle.OpenTime) : 0m;
		var stopHigh = _atr.IsFormed ? NumberValue(_stopHigh, candle.ClosePrice + atr * AtrMultiplier, candle.OpenTime) : 0m;
		var previousBull = _previousBull;
		var previousBear = _previousBear;
		_previousBull = _bullPositive.IsFormed ? bull : null;
		_previousBear = _bearPositive.IsFormed ? bear : null;
		if (!_mean.IsFormed || !_deviation.IsFormed || !_squeezeMean.IsFormed || !_squeezeDeviation.IsFormed || !_kc.IsFormed || !_kcAtr.IsFormed || !_atr.IsFormed)
			return;
		if (previousBull is null || previousBear is null || !_stopLow.IsFormed)
			return;
		var squeezeOff = squeezeMean + squeezeDeviation * SqueezeBbMultiplier > kc + kcAtr * KcMultiplier || squeezeMean - squeezeDeviation * SqueezeBbMultiplier < kc - kcAtr * KcMultiplier;
		var isBuy = squeezeOff && previousBull <= Threshold && bull > Threshold;
		var isSell = squeezeOff && previousBear <= Threshold && bear > Threshold;
		if (!CanTrade)
			return;
		decimal? target = null;
		if (Position > 0m && (candle.ClosePrice <= _entryStop || candle.ClosePrice >= _entryPrice + Math.Abs(_entryPrice - _entryStop) * RrRatio))
			target = 0m;
		if (Position < 0m && (candle.ClosePrice >= _entryStop || candle.ClosePrice <= _entryPrice - Math.Abs(_entryPrice - _entryStop) * RrRatio))
			target = 0m;
		if (Position == 0m)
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
				_entryStop = next > 0m ? stopLow : stopHigh;
			}
		}
	}

}
