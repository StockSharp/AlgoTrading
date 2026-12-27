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

/// <summary>Bollinger Width Breakout strategy.</summary>
public class BollingerWidthBreakoutStrategy : Strategy
{
	private readonly StrategyParam<int> _pBollingerLength;
	private readonly StrategyParam<decimal> _pBollingerDeviation;
	private readonly StrategyParam<int> _pAvgPeriod;
	private readonly StrategyParam<decimal> _pMultiplier;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pStopMultiplier;
	private StandardDeviation _deviation;
	private SimpleMovingAverage _average;
	private AverageTrueRange _atr;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private decimal _entryPrice;
	private decimal _filledPosition;
	private readonly Queue<decimal> _samples = [];
	private decimal _entryAtr;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerWidthBreakoutStrategy()
	{
		_pBollingerLength = Param(nameof(BollingerLength), 20)
			.SetGreaterThanZero()
			.SetDisplay("Bollinger Length", "Period of the Bollinger Bands indicator", "Indicators")

			.SetOptimize(10, 50, 5);
		_pBollingerDeviation = Param(nameof(BollingerDeviation), 2.0m)
			.SetGreaterThanZero()
			.SetDisplay("Bollinger Deviation", "Standard deviation multiplier for Bollinger Bands", "Indicators")

			.SetOptimize(1.0m, 3.0m, 0.5m);
		_pAvgPeriod = Param(nameof(AvgPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Average Period", "Period for Bollinger width average calculation", "Indicators")

			.SetOptimize(10, 50, 5);
		_pMultiplier = Param(nameof(Multiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Multiplier", "Standard deviation multiplier for breakout detection", "Indicators")

			.SetOptimize(1.0m, 3.0m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pStopMultiplier = Param(nameof(StopMultiplier), 2)
			.SetGreaterThanZero()
			.SetDisplay("Stop Multiplier", "ATR multiplier for stop-loss", "Risk Management")

			.SetOptimize(1, 5, 1);
		OwnTradeReceived += (_, trade) =>
		{
			var position = Position;
			if (position == 0m)
				_entryPrice = 0m;
			else if (_filledPosition == 0m || Math.Sign(position) != Math.Sign(_filledPosition))
				_entryPrice = trade.Trade.Price;
			else if (Math.Abs(position) > Math.Abs(_filledPosition))
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(position);
			_filledPosition = position;

		};
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Bollinger Length.</summary>
	public int BollingerLength
	{
		get => _pBollingerLength.Value;
		set => _pBollingerLength.Value = value;
	}

	/// <summary>Bollinger Deviation.</summary>
	public decimal BollingerDeviation
	{
		get => _pBollingerDeviation.Value;
		set => _pBollingerDeviation.Value = value;
	}

	/// <summary>Avg Period.</summary>
	public int AvgPeriod
	{
		get => _pAvgPeriod.Value;
		set => _pAvgPeriod.Value = value;
	}

	/// <summary>Multiplier.</summary>
	public decimal Multiplier
	{
		get => _pMultiplier.Value;
		set => _pMultiplier.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Stop Multiplier.</summary>
	public int StopMultiplier
	{
		get => _pStopMultiplier.Value;
		set => _pStopMultiplier.Value = value;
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
		_lastTime = default;
		_pendingOrder = null;
		_samples.Clear();
		_entryPrice = 0m;
		_filledPosition = 0m;
		_entryAtr = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_deviation = new StandardDeviation { Length = BollingerLength };
		_average = new SimpleMovingAverage { Length = BollingerLength };
		_atr = new AverageTrueRange { Length = BollingerLength };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _average);
			Plot(CreateChartArea(), _deviation);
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
		var deviation = CandleValue(_deviation, candle);
		var averagePrice = CandleValue(_average, candle);
		var atr = CandleValue(_atr, candle);
		if (!_deviation.IsFormed || !_average.IsFormed || !_atr.IsFormed)
			return;
		var indicatorValue = 2m * BollingerDeviation * deviation;
		var value = indicatorValue;
		_samples.Enqueue(value);
		if (_samples.Count > AvgPeriod)
			_samples.Dequeue();
		if (_samples.Count < AvgPeriod)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var lower = mean - Multiplier * sd;
		var upper = mean + Multiplier * sd;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (value <= mean || Math.Sign(Position) * (candle.ClosePrice - _entryPrice) <= -StopMultiplier * _entryAtr)
			{
				ApplyTarget(0m);
			}
			return;
		}
		if (sd <= 0m)
			return;
		var side = value > upper ? candle.ClosePrice > averagePrice ? 1 : candle.ClosePrice < averagePrice ? -1 : 0 : 0;
		if (side == 0)
			return;
		_entryAtr = atr;
		ApplyTarget(side * Volume);
	}
}
