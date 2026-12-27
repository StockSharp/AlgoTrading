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
/// <summary>Bollinger Aroon strategy.</summary>
public class BollingerAroonStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBBLength;
	private readonly StrategyParam<decimal> _pBBMultiplier;
	private readonly StrategyParam<int> _pAroonLength;
	private readonly StrategyParam<decimal> _pAroonConfirmation;
	private readonly StrategyParam<decimal> _pAroonStop;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private readonly Queue<decimal> _highs = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerAroonStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame()).SetDisplay("Candle type", "Candle type for strategy calculation.", "General");
		_pBBLength = Param(nameof(BBLength), 20).SetGreaterThanZero().SetDisplay("BB Period", "Bollinger Bands period", "Bollinger Bands");
		_pBBMultiplier = Param(nameof(BBMultiplier), 2.0m).SetDisplay("BB StdDev", "Bollinger Bands standard deviation multiplier", "Bollinger Bands");
		_pAroonLength = Param(nameof(AroonLength), 288).SetGreaterThanZero().SetDisplay("Aroon Period", "Aroon indicator period", "Aroon");
		_pAroonConfirmation = Param(nameof(AroonConfirmation), 90m).SetDisplay("Aroon Confirmation", "Aroon confirmation level", "Aroon");
		_pAroonStop = Param(nameof(AroonStop), 70m).SetDisplay("Aroon Stop", "Aroon stop level", "Aroon");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>BBLength.</summary>
	public int BBLength { get => _pBBLength.Value; set => _pBBLength.Value = value; }
	/// <summary>BBMultiplier.</summary>
	public decimal BBMultiplier { get => _pBBMultiplier.Value; set => _pBBMultiplier.Value = value; }
	/// <summary>Aroon Length.</summary>
	public int AroonLength { get => _pAroonLength.Value; set => _pAroonLength.Value = value; }
	/// <summary>Aroon Confirmation.</summary>
	public decimal AroonConfirmation { get => _pAroonConfirmation.Value; set => _pAroonConfirmation.Value = value; }
	/// <summary>Aroon Stop.</summary>
	public decimal AroonStop { get => _pAroonStop.Value; set => _pAroonStop.Value = value; }

	/// <inheritdoc/>
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => Security is null ? [] : [(Security, CandleType)];
	/// <inheritdoc/>
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_mean = null;
		_deviation = null;
		_highs.Clear();
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new SimpleMovingAverage
		{
			Length = BBLength
		};
		_deviation = new StandardDeviation
		{
			Length = BBLength
		};
		if (BBLength < 2 || BBMultiplier <= 0m)
			throw new InvalidOperationException("Positive band parameters are required.");
		if (AroonLength < 2)
			throw new InvalidOperationException("AroonLength must be at least two.");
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

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading() && (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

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
		var mean = CandleValue(_mean, candle);
		var deviation = CandleValue(_deviation, candle);
		_highs.Enqueue(candle.HighPrice);
		if (_highs.Count > AroonLength)
			_highs.Dequeue();
		if (!_mean.IsFormed || !_deviation.IsFormed || _highs.Count < AroonLength)
			return;
		var highs = _highs.ToArray();
		var maximum = highs.Max();
		var age = highs.Length - 1 - Array.FindLastIndex(highs, value => value == maximum);
		var up = 100m * (AroonLength - age) / AroonLength;
		TradeSignals(candle.ClosePrice < mean - BBMultiplier * deviation && up > AroonConfirmation, false, candle.ClosePrice >= mean + BBMultiplier * deviation || up < AroonStop, false);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		if (!CanTrade)
			return;
		if (Position > 0m && closeLong || Position < 0m && closeShort)
		{
			ApplyTarget(0m);
			return;
		}

		var direction = buy ? 1 : sell ? -1 : 0;
		if (direction != 0 && Position == 0m)
		{
			ApplyTarget(direction * Volume);
			return;
		}
	}
}
