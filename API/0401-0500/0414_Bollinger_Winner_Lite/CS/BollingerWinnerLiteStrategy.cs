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
/// <summary>Bollinger Winner Lite strategy.</summary>
public class BollingerWinnerLiteStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBBLength;
	private readonly StrategyParam<decimal> _pBBMultiplier;
	private readonly StrategyParam<decimal> _pCandlePercent;
	private readonly StrategyParam<bool> _pShowShort;
	private readonly StrategyParam<int> _pCooldownBars;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private int _cooldown;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerWinnerLiteStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle type", "Candle type for strategy calculation.", "General");
		_pBBLength = Param(nameof(BBLength), 20).SetGreaterThanZero().SetDisplay("BB Period", "Bollinger Bands period", "Bollinger Bands");
		_pBBMultiplier = Param(nameof(BBMultiplier), 2m).SetDisplay("BB StdDev", "Bollinger Bands standard deviation multiplier", "Bollinger Bands");
		_pCandlePercent = Param(nameof(CandlePercent), 30m).SetDisplay("Candle %", "Candle percentage below/above the BB", "Strategy");
		_pShowShort = Param(nameof(ShowShort), false).SetDisplay("Short entries", "Enable short entries", "Strategy");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>BBLength.</summary>
	public int BBLength { get => _pBBLength.Value; set => _pBBLength.Value = value; }
	/// <summary>BBMultiplier.</summary>
	public decimal BBMultiplier { get => _pBBMultiplier.Value; set => _pBBMultiplier.Value = value; }
	/// <summary>Candle Percent.</summary>
	public decimal CandlePercent { get => _pCandlePercent.Value; set => _pCandlePercent.Value = value; }
	/// <summary>Show Short.</summary>
	public bool ShowShort { get => _pShowShort.Value; set => _pShowShort.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }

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
		_cooldown = 0;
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
		if (!_mean.IsFormed || !_deviation.IsFormed)
			return;
		var size = candle.HighPrice == candle.LowPrice ? 0m : 100m * Math.Abs(candle.ClosePrice - candle.OpenPrice) / (candle.HighPrice - candle.LowPrice);
		TradeSignals(candle.ClosePrice < mean - BBMultiplier * deviation && size > CandlePercent, ShowShort && candle.ClosePrice > mean + BBMultiplier * deviation && size > CandlePercent, candle.ClosePrice >= mean, candle.ClosePrice <= mean);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position > 0m && closeLong || Position < 0m && closeShort)
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
			return;
		}

		var direction = buy ? 1 : sell ? -1 : 0;
		if (!cooling && direction != 0 && Position == 0m)
		{
			ApplyTarget(direction * Volume);
			_cooldown = CooldownBars;
			return;
		}
	}
}
