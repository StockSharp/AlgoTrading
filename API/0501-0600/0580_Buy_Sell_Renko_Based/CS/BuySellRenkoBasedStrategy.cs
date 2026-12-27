namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using Ecng.Common;
using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Trades completed close-path Renko bricks sized by the preceding formed ATR, with two-brick reversals.</summary>
public class BuySellRenkoBasedStrategy : Strategy
{
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<DataType> _candleType;
	private AverageTrueRange _atr;
	private decimal? _previousAtr, _anchor;
	private int _direction;
	private DateTime _lastTime;
	private Order _pending;

	/// <summary>Wilder ATR length used to size the next source interval's bricks.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>Finished source candles; Renko decisions are independent of their colour.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Initializes the strategy parameters.</summary>
	public BuySellRenkoBasedStrategy()
	{
		_atrLength = Param<int>(nameof(AtrLength), 10).SetDisplay(nameof(AtrLength), "Wilder ATR length used to size the next source interval's bricks.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candles; Renko decisions are independent of their colour.", "Parameters");
		OrderRegistering += order => _pending = order;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_atr = null; _previousAtr = _anchor = null; _direction = 0; _lastTime = default; _pending = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (AtrLength <= 0 || CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("Positive ATR length and a positive source time-frame interval are required.");
		_atr = new AverageTrueRange { Length = AtrLength };
		base.OnStarted2(time);
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null) { DrawCandles(area, subscription); DrawIndicator(area, _atr); DrawOwnTrades(area); }
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return;
		_lastTime = candle.OpenTime;
		var before = _previousAtr;
		var current = _atr.Process(new CandleIndicatorValue(_atr, candle));
		_previousAtr = _atr.IsFormed ? current.GetValue<decimal>() : null;
		if (before is not decimal size || size <= 0m) return;
		if (_anchor is null) { _anchor = candle.ClosePrice; return; }
		var emitted = false;
		if (_direction >= 0 && candle.ClosePrice <= _anchor.Value - (_direction > 0 ? 2m : 1m) * size)
		{
			_anchor -= (_direction > 0 ? 2m : 1m) * size;
			_direction = -1; emitted = true;
		}
		else if (_direction <= 0 && candle.ClosePrice >= _anchor.Value + (_direction < 0 ? 2m : 1m) * size)
		{
			_anchor += (_direction < 0 ? 2m : 1m) * size;
			_direction = 1; emitted = true;
		}
		var distance = (candle.ClosePrice - _anchor.Value) * _direction;
		if (_direction != 0 && distance >= size)
		{
			_anchor += _direction * (distance - distance % size);
			emitted = true;
		}
		if (!emitted || !IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		var change = _direction * Volume - Position;
		if (change > 0m) BuyMarket(change);
		else if (change < 0m) SellMarket(-change);
	}
}
