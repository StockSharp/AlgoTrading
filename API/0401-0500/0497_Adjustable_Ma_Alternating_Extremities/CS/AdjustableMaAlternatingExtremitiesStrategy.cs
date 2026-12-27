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

/// <summary>Adjustable Ma Alternating Extremities strategy.</summary>
public class AdjustableMaAlternatingExtremitiesStrategy : Strategy
{
	private readonly StrategyParam<int> _pLength;
	private readonly StrategyParam<decimal> _pMultiplier;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pCooldownBars;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private decimal? _previousHigh, _previousLow, _previousUpper, _previousLower;
	private Sides? _lastSide;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AdjustableMaAlternatingExtremitiesStrategy()
	{
		_pLength = Param(nameof(Length), 50).SetGreaterThanZero()
			.SetDisplay("Length", "Periods for Bollinger Bands", "General")
			.SetOptimize(20, 100, 10);
		_pMultiplier = Param(nameof(Multiplier), 2m).SetGreaterThanZero()
			.SetDisplay("Multiplier", "Bollinger band width", "General")
			.SetOptimize(1m, 5m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Length.</summary>
	public int Length
	{
		get => _pLength.Value;
		set => _pLength.Value = value;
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

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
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
		_cooldown = 0;
		_barIndex = -1;
		_entryIndex = -1;
		_peak = 0m;
		_previousHigh = _previousLow = _previousUpper = _previousLower = null;
		_lastSide = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new SimpleMovingAverage { Length = Length };
		_deviation = new StandardDeviation { Length = Length };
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
		_barIndex++;
		var mean = CandleValue(_mean, candle);
		var width = CandleValue(_deviation, candle) * Multiplier;
		if (!_mean.IsFormed)
			return;
		var upper = mean + width;
		var lower = mean - width;
		var up = _previousHigh <= _previousUpper && candle.HighPrice > upper;
		var down = _previousLow >= _previousLower && candle.LowPrice < lower;
		var isFirst = _previousHigh is null;
		_previousHigh = candle.HighPrice;
		_previousLow = candle.LowPrice;
		_previousUpper = upper;
		_previousLower = lower;
		if (isFirst)
			return;
		var upperSignal = up && _lastSide != Sides.Buy;
		var lowerSignal = !upperSignal && down && _lastSide != Sides.Sell;
		if (upperSignal)
			_lastSide = Sides.Buy;
		else if (lowerSignal)
			_lastSide = Sides.Sell;
		var isBuy = upperSignal;
		var isSell = lowerSignal;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (false || expired || isSell))
			target = 0m;
		if (Position < 0m && (false || expired || isBuy))
			target = 0m;
		if (canEnter)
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

			}
			_cooldown = CooldownBars;
		}
	}

}
