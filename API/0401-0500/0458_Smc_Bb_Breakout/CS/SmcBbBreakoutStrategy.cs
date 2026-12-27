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

/// <summary>Smc Bb Breakout strategy.</summary>
public class SmcBbBreakoutStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBbLength;
	private readonly StrategyParam<decimal> _pBbWidth;
	private readonly StrategyParam<decimal> _pMomentumBodyPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<int> _pSwingLength;
	private readonly StrategyParam<bool> _pIsMomentumFilterEnabled;
	private readonly Queue<ICandleMessage> _pivots = new();
	private decimal? _swingHigh, _swingLow, _lastBearLow, _lastBullHigh, _bullBlock, _bearBlock;
	private decimal? _previousClose, _previousUpper, _previousLower;
	private Sides? _structure;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public SmcBbBreakoutStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pBbLength = Param(nameof(BbLength), 34).SetGreaterThanZero()
			.SetDisplay("BB Length", "Bollinger Bands period", "Bollinger");
		_pBbWidth = Param(nameof(BbWidth), 2m).SetDisplay("BB Width", "Bollinger width multiplier", "Bollinger");
		_pMomentumBodyPercent = Param(nameof(MomentumBodyPercent), 0.5m).SetDisplay("Momentum Body %", "Minimum body vs range ratio", "Momentum");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pSwingLength = Param(nameof(SwingLength), 2).SetDisplay("Swing Length", "Swing Length", "Strategy");
		_pIsMomentumFilterEnabled = Param(nameof(IsMomentumFilterEnabled), true).SetDisplay("Is Momentum Filter Enabled", "Is Momentum Filter Enabled", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Bb Length.</summary>
	public int BbLength
	{
		get => _pBbLength.Value;
		set => _pBbLength.Value = value;
	}

	/// <summary>Bb Width.</summary>
	public decimal BbWidth
	{
		get => _pBbWidth.Value;
		set => _pBbWidth.Value = value;
	}

	/// <summary>Momentum Body Percent.</summary>
	public decimal MomentumBodyPercent
	{
		get => _pMomentumBodyPercent.Value;
		set => _pMomentumBodyPercent.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Swing Length.</summary>
	public int SwingLength
	{
		get => _pSwingLength.Value;
		set => _pSwingLength.Value = value;
	}

	/// <summary>Is Momentum Filter Enabled.</summary>
	public bool IsMomentumFilterEnabled
	{
		get => _pIsMomentumFilterEnabled.Value;
		set => _pIsMomentumFilterEnabled.Value = value;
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
		_pivots.Clear();
		_swingHigh = _swingLow = _lastBearLow = _lastBullHigh = _bullBlock = _bearBlock = null;
		_previousClose = _previousUpper = _previousLower = null;
		_structure = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new SimpleMovingAverage { Length = BbLength };
		_deviation = new StandardDeviation { Length = BbLength };
		if (SwingLength < 1 || MomentumBodyPercent < 0m || MomentumBodyPercent > 1m)
			throw new InvalidOperationException("A positive swing radius and a body fraction between zero and one are required.");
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
		var deviation = CandleValue(_deviation, candle);
		_pivots.Enqueue(candle);
		if (_pivots.Count > SwingLength * 2 + 1)
			_pivots.Dequeue();
		if (_pivots.Count == SwingLength * 2 + 1)
		{
			var window = _pivots.ToArray();
			var pivot = window[SwingLength];
			if (window.Where((_, index) => index != SwingLength).All(bar => pivot.HighPrice > bar.HighPrice))
				_swingHigh = pivot.HighPrice;
			if (window.Where((_, index) => index != SwingLength).All(bar => pivot.LowPrice < bar.LowPrice))
				_swingLow = pivot.LowPrice;
		}
		var previousClose = _previousClose;
		if (_swingHigh is decimal high && previousClose <= high && candle.ClosePrice > high)
		{
			_structure = Sides.Buy;
			_bullBlock = _lastBearLow;
		}
		else if (_swingLow is decimal low && previousClose >= low && candle.ClosePrice < low)
		{
			_structure = Sides.Sell;
			_bearBlock = _lastBullHigh;
		}
		if (candle.ClosePrice < candle.OpenPrice)
			_lastBearLow = candle.LowPrice;
		else if (candle.ClosePrice > candle.OpenPrice)
			_lastBullHigh = candle.HighPrice;
		var previousUpper = _previousUpper;
		var previousLower = _previousLower;
		_previousClose = candle.ClosePrice;
		_previousUpper = _mean.IsFormed ? mean + deviation * BbWidth : null;
		_previousLower = _mean.IsFormed ? mean - deviation * BbWidth : null;
		if (!_mean.IsFormed || !_deviation.IsFormed)
			return;
		if (previousUpper is null)
			return;
		var range = candle.HighPrice - candle.LowPrice;
		var momentum = !IsMomentumFilterEnabled || range > 0m && Math.Abs(candle.ClosePrice - candle.OpenPrice) / range >= MomentumBodyPercent;
		var isBuy = momentum && _structure == Sides.Buy && previousClose <= previousUpper && candle.ClosePrice > _previousUpper;
		var isSell = momentum && _structure == Sides.Sell && previousClose >= previousLower && candle.ClosePrice < _previousLower;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (candle.ClosePrice < mean || _bullBlock is decimal bullBlock && candle.ClosePrice < bullBlock || expired || isSell))
			target = 0m;
		if (Position < 0m && (candle.ClosePrice > mean || _bearBlock is decimal bearBlock && candle.ClosePrice > bearBlock || expired || isBuy))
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
