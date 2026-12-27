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

/// <summary>ZScore Buy Sell strategy.</summary>
public class ZScoreBuySellStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pRollingWindow;
	private readonly StrategyParam<decimal> _pZThreshold;
	private readonly StrategyParam<int> _pCoolDown;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private int _lastBuy, _lastSell;
	private int _barIndex;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ZScoreBuySellStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pRollingWindow = Param(nameof(RollingWindow), 80).SetGreaterThanZero()
			.SetDisplay("Rolling Window", "Lookback period", "Parameters")

			.SetOptimize(20, 150, 10);
		_pZThreshold = Param(nameof(ZThreshold), 2.8m).SetGreaterThanZero()
			.SetDisplay("Z Threshold", "Z-score trigger level", "Parameters")

			.SetOptimize(1m, 5m, 0.5m);
		_pCoolDown = Param(nameof(CoolDown), 5).SetDisplay("Cool Down", "Minimum bars between entries on the same side", "Parameters");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Rolling Window.</summary>
	public int RollingWindow
	{
		get => _pRollingWindow.Value;
		set => _pRollingWindow.Value = value;
	}

	/// <summary>ZThreshold.</summary>
	public decimal ZThreshold
	{
		get => _pZThreshold.Value;
		set => _pZThreshold.Value = value;
	}

	/// <summary>Cool Down.</summary>
	public int CoolDown
	{
		get => _pCoolDown.Value;
		set => _pCoolDown.Value = value;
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
		_barIndex = -1;
		_lastBuy = _lastSell = int.MinValue / 2;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new SimpleMovingAverage { Length = RollingWindow };
		_deviation = new StandardDeviation { Length = RollingWindow };
		if (CoolDown < 0 || ZThreshold <= 0m)
			throw new InvalidOperationException("A nonnegative cooldown and positive threshold are required.");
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
		if (!_mean.IsFormed)
			return;
		var z = deviation == 0m ? 0m : (candle.ClosePrice - mean) / deviation;
		var isBuy = z < -ZThreshold && _barIndex - _lastBuy >= CoolDown;
		var isSell = z > ZThreshold && _barIndex - _lastSell >= CoolDown;
		if (!CanTrade)
			return;
		if (isBuy && Position <= 0m)
		{
			ApplyTarget(Volume);
			_lastBuy = _barIndex;
		}
		else if (isSell && Position >= 0m)
		{
			ApplyTarget(-Volume);
			_lastSell = _barIndex;
		}
	}

}
