namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;
using Ecng.Logging;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Charting;
using StockSharp.Messages;

/// <summary>Daily Performance Analysis Strategy with finalized data and explicit inputs.</summary>
public class DailyPerformanceAnalysisStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<decimal> _atrMultiplier;
	private DateTime _lastTime;
	private Order _pending;
	private AverageTrueRange _atr;
	private decimal _upper, _lower, _previousClose, _averageFill, _filledPosition;
	private int _direction;
	private readonly decimal[] _weekdayProfit = new decimal[7], _monthdayProfit = new decimal[31];

	/// <summary>Initializes the strategy parameters.</summary>
	public DailyPerformanceAnalysisStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 10).SetDisplay(nameof(AtrLength), "AtrLength calculation length.", "Parameters");
		_atrMultiplier = Param<decimal>(nameof(AtrMultiplier), 3m).SetDisplay(nameof(AtrMultiplier), "AtrMultiplier threshold.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var signed = trade.Order.Side == Sides.Buy ? trade.Trade.Volume : -trade.Trade.Volume;
			if (_filledPosition != 0m && Math.Sign(_filledPosition) != Math.Sign(signed))
			{
				var closed = Math.Min(Math.Abs(_filledPosition), Math.Abs(signed));
				var profit = closed * (trade.Trade.Price - _averageFill) * Math.Sign(_filledPosition);
				_weekdayProfit[(int)CurrentTime.DayOfWeek] += profit; _monthdayProfit[CurrentTime.Day - 1] += profit;
				this.AddInfoLog("Realized {0}: weekday={1}, monthday={2}, profit={3}", CurrentTime, CurrentTime.DayOfWeek, CurrentTime.Day, profit);
			}
			if (Position != 0m && Math.Sign(Position) != Math.Sign(_filledPosition)) _averageFill = trade.Trade.Price;
			else if (Math.Abs(Position) > Math.Abs(_filledPosition)) _averageFill = (_averageFill * Math.Abs(_filledPosition) + trade.Trade.Price * Math.Abs(signed)) / Math.Abs(Position);
			_filledPosition = Position;
		};
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>AtrLength calculation length.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>AtrMultiplier threshold.</summary>
	public decimal AtrMultiplier
	{
		get => _atrMultiplier.Value;
		set => _atrMultiplier.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_upper = _lower = _previousClose = _averageFill = _filledPosition = 0m; _direction = 0;
		Array.Clear(_weekdayProfit); Array.Clear(_monthdayProfit);
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || AtrLength < 1 || AtrMultiplier <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_atr = new AverageTrueRange { Length = AtrLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(CreateChartArea(), _atr);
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
		var result = _atr.Process(new CandleIndicatorValue(_atr, candle)); var previousClose = _previousClose; _previousClose = candle.ClosePrice;
		if (!_atr.IsFormed || result.IsEmpty) return;
		var distance = result.GetValue<decimal>() * AtrMultiplier; var middle = (candle.HighPrice + candle.LowPrice) / 2m;
		var upper = middle + distance; var lower = middle - distance; var oldDirection = _direction;
		if (_direction == 0) _direction = 1;
		else
		{
			upper = upper < _upper || previousClose > _upper ? upper : _upper;
			lower = lower > _lower || previousClose < _lower ? lower : _lower;
			if (_direction < 0 && candle.ClosePrice > upper) _direction = 1;
			else if (_direction > 0 && candle.ClosePrice < lower) _direction = -1;
		}
		_upper = upper; _lower = lower;
		if (oldDirection != 0 && _direction != oldDirection && CanTrade()) MoveTo(_direction * Volume);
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
	/// <summary>Realized gross price profit grouped by UTC closing-fill weekday.</summary>
	public decimal GetWeekdayProfit(DayOfWeek day) => _weekdayProfit[(int)day];

	/// <summary>Realized gross price profit grouped by UTC closing-fill day of month, one through thirty-one.</summary>
	public decimal GetMonthdayProfit(int day) => _monthdayProfit[day - 1];

}
