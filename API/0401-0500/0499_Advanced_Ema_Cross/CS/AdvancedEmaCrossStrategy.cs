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

/// <summary>Advanced Ema Cross strategy.</summary>
public class AdvancedEmaCrossStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pEmaShortLength;
	private readonly StrategyParam<int> _pEmaLongLength;
	private readonly StrategyParam<int> _pAdxPeriod;
	private readonly StrategyParam<decimal> _pAdxHighLevel;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<int> _pAtrLength;
	private readonly StrategyParam<int> _pSupertrendLength;
	private readonly StrategyParam<decimal> _pSupertrendMultiplier;
	private readonly StrategyParam<int> _pRegimeEmaLength;
	private readonly StrategyParam<decimal> _pBullAtrThreshold;
	private readonly StrategyParam<decimal> _pBearAtrThreshold;
	private readonly StrategyParam<int> _pMinimumHoldBars;
	private readonly StrategyParam<decimal> _pBullStopPercent;
	private readonly StrategyParam<decimal> _pBullTakePercent;
	private readonly StrategyParam<decimal> _pBearStopPercent;
	private readonly StrategyParam<decimal> _pBearTakePercent;
	private decimal? _previousDifference;
	private decimal _entryStop, _entryTake;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private ExponentialMovingAverage _regime;
	private AverageTrueRange _atr;
	private AverageDirectionalIndex _adx;
	private SuperTrend _trend;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AdvancedEmaCrossStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pEmaShortLength = Param(nameof(EmaShortLength), 8).SetGreaterThanZero()
			.SetDisplay("EMA Short Length", "Short EMA period", "EMA");
		_pEmaLongLength = Param(nameof(EmaLongLength), 20).SetGreaterThanZero()
			.SetDisplay("EMA Long Length", "Long EMA period", "EMA");
		_pAdxPeriod = Param(nameof(AdxPeriod), 14).SetGreaterThanZero()
			.SetDisplay("ADX Period", "ADX calculation period", "ADX");
		_pAdxHighLevel = Param(nameof(AdxHighLevel), 20m).SetDisplay("ADX Level", "ADX threshold for trending market", "ADX");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		_pAtrLength = Param(nameof(AtrLength), 14).SetDisplay("Atr Length", "Atr Length", "Strategy");
		_pSupertrendLength = Param(nameof(SupertrendLength), 10).SetDisplay("Supertrend Length", "Supertrend Length", "Strategy");
		_pSupertrendMultiplier = Param(nameof(SupertrendMultiplier), 3m).SetDisplay("Supertrend Multiplier", "Supertrend Multiplier", "Strategy");
		_pRegimeEmaLength = Param(nameof(RegimeEmaLength), 50).SetDisplay("Regime Ema Length", "Regime Ema Length", "Strategy");
		_pBullAtrThreshold = Param(nameof(BullAtrThreshold), 0.1m).SetDisplay("Bull Atr Threshold", "Bull Atr Threshold", "Strategy");
		_pBearAtrThreshold = Param(nameof(BearAtrThreshold), 0.2m).SetDisplay("Bear Atr Threshold", "Bear Atr Threshold", "Strategy");
		_pMinimumHoldBars = Param(nameof(MinimumHoldBars), 3).SetDisplay("Minimum Hold Bars", "Minimum Hold Bars", "Strategy");
		_pBullStopPercent = Param(nameof(BullStopPercent), 1m).SetDisplay("Bull Stop Percent", "Bull Stop Percent", "Strategy");
		_pBullTakePercent = Param(nameof(BullTakePercent), 2m).SetDisplay("Bull Take Percent", "Bull Take Percent", "Strategy");
		_pBearStopPercent = Param(nameof(BearStopPercent), 2m).SetDisplay("Bear Stop Percent", "Bear Stop Percent", "Strategy");
		_pBearTakePercent = Param(nameof(BearTakePercent), 3m).SetDisplay("Bear Take Percent", "Bear Take Percent", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Ema Short Length.</summary>
	public int EmaShortLength
	{
		get => _pEmaShortLength.Value;
		set => _pEmaShortLength.Value = value;
	}

	/// <summary>Ema Long Length.</summary>
	public int EmaLongLength
	{
		get => _pEmaLongLength.Value;
		set => _pEmaLongLength.Value = value;
	}

	/// <summary>Adx Period.</summary>
	public int AdxPeriod
	{
		get => _pAdxPeriod.Value;
		set => _pAdxPeriod.Value = value;
	}

	/// <summary>Adx High Level.</summary>
	public decimal AdxHighLevel
	{
		get => _pAdxHighLevel.Value;
		set => _pAdxHighLevel.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Atr Length.</summary>
	public int AtrLength
	{
		get => _pAtrLength.Value;
		set => _pAtrLength.Value = value;
	}

	/// <summary>Supertrend Length.</summary>
	public int SupertrendLength
	{
		get => _pSupertrendLength.Value;
		set => _pSupertrendLength.Value = value;
	}

	/// <summary>Supertrend Multiplier.</summary>
	public decimal SupertrendMultiplier
	{
		get => _pSupertrendMultiplier.Value;
		set => _pSupertrendMultiplier.Value = value;
	}

	/// <summary>Regime Ema Length.</summary>
	public int RegimeEmaLength
	{
		get => _pRegimeEmaLength.Value;
		set => _pRegimeEmaLength.Value = value;
	}

	/// <summary>Bull Atr Threshold.</summary>
	public decimal BullAtrThreshold
	{
		get => _pBullAtrThreshold.Value;
		set => _pBullAtrThreshold.Value = value;
	}

	/// <summary>Bear Atr Threshold.</summary>
	public decimal BearAtrThreshold
	{
		get => _pBearAtrThreshold.Value;
		set => _pBearAtrThreshold.Value = value;
	}

	/// <summary>Minimum Hold Bars.</summary>
	public int MinimumHoldBars
	{
		get => _pMinimumHoldBars.Value;
		set => _pMinimumHoldBars.Value = value;
	}

	/// <summary>Bull Stop Percent.</summary>
	public decimal BullStopPercent
	{
		get => _pBullStopPercent.Value;
		set => _pBullStopPercent.Value = value;
	}

	/// <summary>Bull Take Percent.</summary>
	public decimal BullTakePercent
	{
		get => _pBullTakePercent.Value;
		set => _pBullTakePercent.Value = value;
	}

	/// <summary>Bear Stop Percent.</summary>
	public decimal BearStopPercent
	{
		get => _pBearStopPercent.Value;
		set => _pBearStopPercent.Value = value;
	}

	/// <summary>Bear Take Percent.</summary>
	public decimal BearTakePercent
	{
		get => _pBearTakePercent.Value;
		set => _pBearTakePercent.Value = value;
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
		_fillPosition = _entryPrice = 0m;
		_lastTime = default;
		_pendingOrder = null;
		_cooldown = 0;
		_barIndex = -1;
		_entryIndex = -1;
		_peak = 0m;
		_previousDifference = null;
		_entryStop = _entryTake = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_fast = new ExponentialMovingAverage { Length = EmaShortLength };
		_slow = new ExponentialMovingAverage { Length = EmaLongLength };
		_regime = new ExponentialMovingAverage { Length = RegimeEmaLength };
		_atr = new AverageTrueRange { Length = AtrLength };
		_adx = new AverageDirectionalIndex { Length = AdxPeriod };
		_trend = new SuperTrend { Length = SupertrendLength, Multiplier = SupertrendMultiplier };

		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _fast);
			Plot(area, _slow);
			Plot(area, _regime);
			Plot(area, _trend);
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

	private void RecordFill(MyTrade fill)
	{
		var change = fill.Order.Side == Sides.Buy ? fill.Trade.Volume : -fill.Trade.Volume;
		if (_fillPosition == 0m || Math.Sign(_fillPosition) == Math.Sign(change))
			_entryPrice = (_entryPrice * Math.Abs(_fillPosition) + fill.Trade.Price * Math.Abs(change)) / (Math.Abs(_fillPosition) + Math.Abs(change));
		else if (Math.Abs(change) > Math.Abs(_fillPosition))
			_entryPrice = fill.Trade.Price;
		_fillPosition += change;
		if (_fillPosition == 0m)
			_entryPrice = 0m;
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
		var fast = CandleValue(_fast, candle);
		var slow = CandleValue(_slow, candle);
		var regime = CandleValue(_regime, candle);
		var atr = CandleValue(_atr, candle);
		var adx = ((IAverageDirectionalIndexValue)_adx.Process(candle)).MovingAverage ?? 0m;
		var trend = CandleValue(_trend, candle);
		var previous = _previousDifference;
		_previousDifference = _slow.IsFormed ? fast - slow : null;
		if (!_fast.IsFormed || !_slow.IsFormed || !_regime.IsFormed || !_atr.IsFormed || !_adx.IsFormed || !_trend.IsFormed)
			return;
		if (previous is null)
			return;
		var isBull = candle.ClosePrice >= regime;
		var isBuy = previous <= 0m && fast > slow && candle.ClosePrice > trend && atr / candle.ClosePrice * 100m > (isBull ? BullAtrThreshold : BearAtrThreshold);
		var isSell = false;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		else if (Position < 0m)
			_peak = Math.Min(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (candle.ClosePrice <= _entryPrice * (1m - _entryStop / 100m) || candle.ClosePrice >= _entryPrice * (1m + _entryTake / 100m) || _barIndex - _entryIndex >= MinimumHoldBars && (previous >= 0m && fast < slow || adx > AdxHighLevel) || expired || isSell))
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
				_entryStop = isBull ? BullStopPercent : BearStopPercent;
				_entryTake = isBull ? BullTakePercent : BearTakePercent;
			}
			_cooldown = CooldownBars;
		}
	}

}
