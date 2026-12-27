namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Color Code Overlay Strategy</summary>
public class ColorCodeOverlayStrategy : Strategy
{
	private readonly StrategyParam<Sides?> _tradeDirection;
	private readonly StrategyParam<TimeSpan> _startTime;
	private readonly StrategyParam<TimeSpan> _endTime;
	private readonly StrategyParam<decimal> _stopLossPips;
	private readonly StrategyParam<decimal> _takeProfitPips;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private decimal _entryPrice, _filledPosition, _stopPrice, _targetPrice;
	private int _color;

	/// <summary>Initializes the strategy parameters.</summary>
	public ColorCodeOverlayStrategy()
	{
		_tradeDirection = Param<Sides?>(nameof(TradeDirection), null).SetDisplay(nameof(TradeDirection), "Allowed entry side, or both when null.", "Parameters");
		_startTime = Param<TimeSpan>(nameof(StartTime), TimeSpan.Zero).SetDisplay(nameof(StartTime), "UTC session start; wraparound is supported.", "Parameters");
		_endTime = Param<TimeSpan>(nameof(EndTime), TimeSpan.FromDays(1)).SetDisplay(nameof(EndTime), "UTC session end, exclusive.", "Parameters");
		_stopLossPips = Param<decimal>(nameof(StopLossPips), 100m).SetDisplay(nameof(StopLossPips), "Stop distance in instrument price steps.", "Parameters");
		_takeProfitPips = Param<decimal>(nameof(TakeProfitPips), 200m).SetDisplay(nameof(TakeProfitPips), "Profit distance in instrument price steps.", "Parameters");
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

	/// <summary>Allowed entry side, or both when null.</summary>
	public Sides? TradeDirection
	{
		get => _tradeDirection.Value;
		set => _tradeDirection.Value = value;
	}

	/// <summary>UTC session start; wraparound is supported.</summary>
	public TimeSpan StartTime
	{
		get => _startTime.Value;
		set => _startTime.Value = value;
	}

	/// <summary>UTC session end, exclusive.</summary>
	public TimeSpan EndTime
	{
		get => _endTime.Value;
		set => _endTime.Value = value;
	}

	/// <summary>Stop distance in instrument price steps.</summary>
	public decimal StopLossPips
	{
		get => _stopLossPips.Value;
		set => _stopLossPips.Value = value;
	}

	/// <summary>Profit distance in instrument price steps.</summary>
	public decimal TakeProfitPips
	{
		get => _takeProfitPips.Value;
		set => _takeProfitPips.Value = value;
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
		_color = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || StartTime < TimeSpan.Zero || StartTime >= TimeSpan.FromDays(1) || EndTime < TimeSpan.Zero || EndTime > TimeSpan.FromDays(1) || StartTime == EndTime || StopLossPips <= 0m || TakeProfitPips <= 0m || Security.PriceStep is not decimal step || step <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var previous = _color; var range = candle.HighPrice - candle.LowPrice; var body = candle.ClosePrice - candle.OpenPrice;
		if (range > 0m && Math.Abs(body) > range * 0.01m) _color = Math.Sign(body);
		if (!CanTrade()) return;
		if (Position != 0m && (Position > 0m ? candle.LowPrice <= _stopPrice || candle.HighPrice >= _targetPrice : candle.HighPrice >= _stopPrice || candle.LowPrice <= _targetPrice))
		{ MoveTo(0m); return; }
		var time = candle.OpenTime.TimeOfDay; var inside = StartTime < EndTime ? time >= StartTime && time < EndTime : time >= StartTime || time < EndTime;
		if (!inside) return;
		if (previous == -1 && _color == 1) MoveTo(TradeDirection is Sides.Sell ? 0m : Volume);
		else if (previous == 1 && _color == -1) MoveTo(TradeDirection is Sides.Buy ? 0m : -Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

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
		var side = Math.Sign(Position); var step = Security.PriceStep.Value;
		_stopPrice = _entryPrice - side * StopLossPips * step; _targetPrice = _entryPrice + side * TakeProfitPips * step;
	}

}
