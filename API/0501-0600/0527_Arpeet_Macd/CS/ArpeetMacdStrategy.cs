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

/// <summary>Arpeet Macd strategy.</summary>
public class ArpeetMacdStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pFastLength;
	private readonly StrategyParam<int> _pSlowLength;
	private readonly StrategyParam<int> _pSignalLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private ExponentialMovingAverage _macdFast, _macdSlow, _signal;
	private decimal? _previousDifference;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ArpeetMacdStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pFastLength = Param(nameof(FastLength), 12).SetGreaterThanZero()
			.SetDisplay("Fast MA", "Fast MA period", "Indicators");
		_pSlowLength = Param(nameof(SlowLength), 26).SetGreaterThanZero()
			.SetDisplay("Slow MA", "Slow MA period", "Indicators");
		_pSignalLength = Param(nameof(SignalLength), 9).SetGreaterThanZero()
			.SetDisplay("Signal Length", "Signal line period", "Indicators");
		_pCooldownBars = Param(nameof(CooldownBars), 350).SetDisplay("Cooldown Bars", "Bars between trades", "Trading");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Fast Length.</summary>
	public int FastLength
	{
		get => _pFastLength.Value;
		set => _pFastLength.Value = value;
	}

	/// <summary>Slow Length.</summary>
	public int SlowLength
	{
		get => _pSlowLength.Value;
		set => _pSlowLength.Value = value;
	}

	/// <summary>Signal Length.</summary>
	public int SignalLength
	{
		get => _pSignalLength.Value;
		set => _pSignalLength.Value = value;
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
		_previousDifference = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_macdFast = new ExponentialMovingAverage { Length = FastLength };
		_macdSlow = new ExponentialMovingAverage { Length = SlowLength };
		_signal = new ExponentialMovingAverage { Length = SignalLength };
		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _macdFast);
			Plot(area, _macdSlow);
			Plot(CreateChartArea(), _signal);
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
		var macd = CandleValue(_macdFast, candle) - CandleValue(_macdSlow, candle);
		if (!_macdFast.IsFormed || !_macdSlow.IsFormed)
			return;
		var signal = NumberValue(_signal, macd, candle.OpenTime);
		if (!_signal.IsFormed)
			return;
		var previous = _previousDifference;
		var difference = macd - signal;
		_previousDifference = difference;
		if (previous is null)
			return;
		var isBuy = previous <= 0m && difference > 0m && macd < 0m;
		var isSell = previous >= 0m && difference < 0m && macd > 0m;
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
