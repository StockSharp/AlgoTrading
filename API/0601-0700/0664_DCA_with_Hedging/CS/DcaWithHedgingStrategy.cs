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

/// <summary>DCA Strategy with Hedging with finalized data and explicit inputs.</summary>
public class DcaWithHedgingStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _emaLength;
	private readonly StrategyParam<decimal> _dcaIntervalPercent;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private readonly StrategyParam<decimal> _initialPositionSize;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _ema;
	private decimal _entryPrice, _filledPosition, _lastFill;
	private int _above, _below;

	/// <summary>Initializes the strategy parameters.</summary>
	public DcaWithHedgingStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_emaLength = Param<int>(nameof(EmaLength), 50).SetDisplay(nameof(EmaLength), "EmaLength calculation length.", "Parameters");
		_dcaIntervalPercent = Param<decimal>(nameof(DcaIntervalPercent), 2m).SetDisplay(nameof(DcaIntervalPercent), "DcaIntervalPercent threshold.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 2m).SetDisplay(nameof(TakeProfitPercent), "TakeProfitPercent threshold.", "Parameters");
		_initialPositionSize = Param<decimal>(nameof(InitialPositionSize), 1m).SetDisplay(nameof(InitialPositionSize), "InitialPositionSize threshold.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var current = Position;
			if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition))
			{
				_entryPrice = trade.Trade.Price;
			}
			else if (Math.Abs(current) > Math.Abs(_filledPosition))
			{
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
			}
			_filledPosition = current;
		};
		OwnTradeReceived += (_, trade) => { if (Position != 0m) _lastFill = trade.Trade.Price; };
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>EmaLength calculation length.</summary>
	public int EmaLength
	{
		get => _emaLength.Value;
		set => _emaLength.Value = value;
	}

	/// <summary>DcaIntervalPercent threshold.</summary>
	public decimal DcaIntervalPercent
	{
		get => _dcaIntervalPercent.Value;
		set => _dcaIntervalPercent.Value = value;
	}

	/// <summary>TakeProfitPercent threshold.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
	}

	/// <summary>InitialPositionSize threshold.</summary>
	public decimal InitialPositionSize
	{
		get => _initialPositionSize.Value;
		set => _initialPositionSize.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_entryPrice = _filledPosition = _lastFill = 0m; _above = _below = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || EmaLength < 1 || DcaIntervalPercent <= 0m || DcaIntervalPercent >= 100m || TakeProfitPercent <= 0m || InitialPositionSize <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_ema = new ExponentialMovingAverage { Length = EmaLength };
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
		if (Read(_ema, candle.ClosePrice, candle.OpenTime) is not decimal ema) return;
		_above = candle.ClosePrice > ema ? _above + 1 : 0; _below = candle.ClosePrice < ema ? _below + 1 : 0;
		if (!CanTrade()) return;
		if (Position != 0m)
		{
			var sign = Math.Sign(Position);
			if (sign > 0 ? candle.ClosePrice >= _entryPrice * (1m + TakeProfitPercent / 100m) : candle.ClosePrice <= _entryPrice * (1m - TakeProfitPercent / 100m)) { MoveTo(0m); return; }
			if (sign > 0 ? candle.ClosePrice <= _lastFill * (1m - DcaIntervalPercent / 100m) : candle.ClosePrice >= _lastFill * (1m + DcaIntervalPercent / 100m)) MoveTo(Position + sign * InitialPositionSize);
			return;
		}
		if (_above >= 3) MoveTo(InitialPositionSize); else if (_below >= 3) MoveTo(-InitialPositionSize);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>() : null;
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
