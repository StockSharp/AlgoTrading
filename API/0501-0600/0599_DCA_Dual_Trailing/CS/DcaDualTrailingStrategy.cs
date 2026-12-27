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

/// <summary>DCA Dual Trailing Strategy</summary>
public class DcaDualTrailingStrategy : Strategy
{
	private readonly StrategyParam<int> _fastEmaPeriod;
	private readonly StrategyParam<int> _slowEmaPeriod;
	private readonly StrategyParam<bool> _isDateFilterEnabled;
	private readonly StrategyParam<DateTime> _startTime;
	private readonly StrategyParam<bool> _isAtrSpacing;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<decimal> _atrSo1Multiplier;
	private readonly StrategyParam<decimal> _atrSo2Multiplier;
	private readonly StrategyParam<decimal> _so1Percent;
	private readonly StrategyParam<decimal> _so2Percent;
	private readonly StrategyParam<int> _cooldownBars;
	private readonly StrategyParam<decimal> _baseOrderUsd;
	private readonly StrategyParam<decimal> _safetyOrder1Usd;
	private readonly StrategyParam<decimal> _safetyOrder2Usd;
	private readonly StrategyParam<decimal> _trailingStopPercent;
	private readonly StrategyParam<decimal> _lockInTriggerPercent;
	private readonly StrategyParam<decimal> _lockInTrailPercent;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _fast, _slow;
	private AverageTrueRange _atr;
	private decimal? _previousFast, _previousSlow;
	private decimal _entryPrice, _filledPosition, _anchor, _entryAtr, _plannedAtr, _high, _stop;
	private int _barIndex, _lastAdd, _stage, _plannedStage;
	private bool _isLocked;

	/// <summary>Initializes the strategy parameters.</summary>
	public DcaDualTrailingStrategy()
	{
		_fastEmaPeriod = Param<int>(nameof(FastEmaPeriod), 12).SetDisplay(nameof(FastEmaPeriod), "Fast close EMA.", "Parameters");
		_slowEmaPeriod = Param<int>(nameof(SlowEmaPeriod), 26).SetDisplay(nameof(SlowEmaPeriod), "Slow close EMA.", "Parameters");
		_isDateFilterEnabled = Param<bool>(nameof(IsDateFilterEnabled), false).SetDisplay(nameof(IsDateFilterEnabled), "Require the entry date to reach StartTime.", "Parameters");
		_startTime = Param<DateTime>(nameof(StartTime), new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay(nameof(StartTime), "UTC start for new entries.", "Parameters");
		_isAtrSpacing = Param<bool>(nameof(IsAtrSpacing), true).SetDisplay(nameof(IsAtrSpacing), "Use frozen entry ATR for safety-order spacing.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 14).SetDisplay(nameof(AtrLength), "Wilder ATR length.", "Parameters");
		_atrSo1Multiplier = Param<decimal>(nameof(AtrSo1Multiplier), 1m).SetDisplay(nameof(AtrSo1Multiplier), "First safety distance in entry ATR.", "Parameters");
		_atrSo2Multiplier = Param<decimal>(nameof(AtrSo2Multiplier), 2m).SetDisplay(nameof(AtrSo2Multiplier), "Second safety distance in entry ATR.", "Parameters");
		_so1Percent = Param<decimal>(nameof(So1Percent), 1m).SetDisplay(nameof(So1Percent), "First fallback distance in percent.", "Parameters");
		_so2Percent = Param<decimal>(nameof(So2Percent), 2m).SetDisplay(nameof(So2Percent), "Second fallback distance in percent.", "Parameters");
		_cooldownBars = Param<int>(nameof(CooldownBars), 1).SetDisplay(nameof(CooldownBars), "Completed-bar spacing between additions.", "Parameters");
		_baseOrderUsd = Param<decimal>(nameof(BaseOrderUsd), 1000m).SetDisplay(nameof(BaseOrderUsd), "Base order notional in quote currency.", "Parameters");
		_safetyOrder1Usd = Param<decimal>(nameof(SafetyOrder1Usd), 1000m).SetDisplay(nameof(SafetyOrder1Usd), "First safety order notional.", "Parameters");
		_safetyOrder2Usd = Param<decimal>(nameof(SafetyOrder2Usd), 2000m).SetDisplay(nameof(SafetyOrder2Usd), "Second safety order notional.", "Parameters");
		_trailingStopPercent = Param<decimal>(nameof(TrailingStopPercent), 2m).SetDisplay(nameof(TrailingStopPercent), "Standard trail from the best close.", "Parameters");
		_lockInTriggerPercent = Param<decimal>(nameof(LockInTriggerPercent), 1m).SetDisplay(nameof(LockInTriggerPercent), "Gain from actual average entry activating the second trail.", "Parameters");
		_lockInTrailPercent = Param<decimal>(nameof(LockInTrailPercent), 0.5m).SetDisplay(nameof(LockInTrailPercent), "Second trail from best close after activation.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var current = Position;
			if (_filledPosition == 0m && current > 0m)
			{
				_entryPrice = _anchor = _high = trade.Trade.Price; _entryAtr = _plannedAtr;
				_stop = _entryPrice * (1m - TrailingStopPercent / 100m); _stage = 0; _isLocked = false; _lastAdd = _barIndex;
			}
			else if (current > _filledPosition)
			{
				_entryPrice = (_entryPrice * _filledPosition + trade.Trade.Price * trade.Trade.Volume) / current;
				if (_plannedStage == 0) { _anchor = _entryPrice; _high = Math.Max(_high, _entryPrice); _stop = Math.Max(_stop, _entryPrice * (1m - TrailingStopPercent / 100m)); }
				if (_plannedStage > _stage) { _stage = _plannedStage; _lastAdd = _barIndex; }
			}
			_filledPosition = current;
		};
	}

	/// <summary>Fast close EMA.</summary>
	public int FastEmaPeriod
	{
		get => _fastEmaPeriod.Value;
		set => _fastEmaPeriod.Value = value;
	}

	/// <summary>Slow close EMA.</summary>
	public int SlowEmaPeriod
	{
		get => _slowEmaPeriod.Value;
		set => _slowEmaPeriod.Value = value;
	}

	/// <summary>Require the entry date to reach StartTime.</summary>
	public bool IsDateFilterEnabled
	{
		get => _isDateFilterEnabled.Value;
		set => _isDateFilterEnabled.Value = value;
	}

	/// <summary>UTC start for new entries.</summary>
	public DateTime StartTime
	{
		get => _startTime.Value;
		set => _startTime.Value = value;
	}

	/// <summary>Use frozen entry ATR for safety-order spacing.</summary>
	public bool IsAtrSpacing
	{
		get => _isAtrSpacing.Value;
		set => _isAtrSpacing.Value = value;
	}

	/// <summary>Wilder ATR length.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>First safety distance in entry ATR.</summary>
	public decimal AtrSo1Multiplier
	{
		get => _atrSo1Multiplier.Value;
		set => _atrSo1Multiplier.Value = value;
	}

	/// <summary>Second safety distance in entry ATR.</summary>
	public decimal AtrSo2Multiplier
	{
		get => _atrSo2Multiplier.Value;
		set => _atrSo2Multiplier.Value = value;
	}

	/// <summary>First fallback distance in percent.</summary>
	public decimal So1Percent
	{
		get => _so1Percent.Value;
		set => _so1Percent.Value = value;
	}

	/// <summary>Second fallback distance in percent.</summary>
	public decimal So2Percent
	{
		get => _so2Percent.Value;
		set => _so2Percent.Value = value;
	}

	/// <summary>Completed-bar spacing between additions.</summary>
	public int CooldownBars
	{
		get => _cooldownBars.Value;
		set => _cooldownBars.Value = value;
	}

	/// <summary>Base order notional in quote currency.</summary>
	public decimal BaseOrderUsd
	{
		get => _baseOrderUsd.Value;
		set => _baseOrderUsd.Value = value;
	}

	/// <summary>First safety order notional.</summary>
	public decimal SafetyOrder1Usd
	{
		get => _safetyOrder1Usd.Value;
		set => _safetyOrder1Usd.Value = value;
	}

	/// <summary>Second safety order notional.</summary>
	public decimal SafetyOrder2Usd
	{
		get => _safetyOrder2Usd.Value;
		set => _safetyOrder2Usd.Value = value;
	}

	/// <summary>Standard trail from the best close.</summary>
	public decimal TrailingStopPercent
	{
		get => _trailingStopPercent.Value;
		set => _trailingStopPercent.Value = value;
	}

	/// <summary>Gain from actual average entry activating the second trail.</summary>
	public decimal LockInTriggerPercent
	{
		get => _lockInTriggerPercent.Value;
		set => _lockInTriggerPercent.Value = value;
	}

	/// <summary>Second trail from best close after activation.</summary>
	public decimal LockInTrailPercent
	{
		get => _lockInTrailPercent.Value;
		set => _lockInTrailPercent.Value = value;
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
		_fast = _slow = null; _atr = null; _previousFast = _previousSlow = null;
		_entryPrice = _filledPosition = _anchor = _entryAtr = _plannedAtr = _high = _stop = 0m;
		_barIndex = _lastAdd = _stage = _plannedStage = 0; _isLocked = false;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaPeriod < 1 || SlowEmaPeriod <= FastEmaPeriod || StartTime.Kind != DateTimeKind.Utc || AtrLength < 1 || AtrSo1Multiplier <= 0m || AtrSo2Multiplier <= AtrSo1Multiplier || So1Percent <= 0m || So2Percent <= So1Percent || CooldownBars < 0 || BaseOrderUsd <= 0m || SafetyOrder1Usd <= 0m || SafetyOrder2Usd <= 0m || TrailingStopPercent <= 0m || TrailingStopPercent >= 100m || LockInTriggerPercent < 0m || LockInTrailPercent <= 0m || LockInTrailPercent >= 100m || Security.VolumeStep is not decimal step || step <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_fast = new() { Length = FastEmaPeriod }; _slow = new() { Length = SlowEmaPeriod }; _atr = new() { Length = AtrLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _fast);
			Plot(area, _slow);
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
		_barIndex++;
		var fast = Read(_fast, candle.ClosePrice, candle.OpenTime); var slow = Read(_slow, candle.ClosePrice, candle.OpenTime);
		var pf = _previousFast; var pl = _previousSlow; _previousFast = fast; _previousSlow = slow;
		var value = _atr.Process(new CandleIndicatorValue(_atr, candle));
		if (!CanTrade() || !_atr.IsFormed || fast is not decimal f || slow is not decimal l || pf is not decimal previousFast || pl is not decimal previousSlow) return;
		if (Position > 0m)
		{
			if (candle.ClosePrice <= _stop || previousFast >= previousSlow && f < l) { MoveTo(0m); return; }
			_high = Math.Max(_high, candle.ClosePrice);
			if (candle.ClosePrice >= _entryPrice * (1m + LockInTriggerPercent / 100m)) _isLocked = true;
			_stop = Math.Max(_stop, _high * (1m - TrailingStopPercent / 100m));
			if (_isLocked) _stop = Math.Max(_stop, _high * (1m - LockInTrailPercent / 100m));
			if (_stage >= 2 || _barIndex - _lastAdd < CooldownBars) return;
			var distance = IsAtrSpacing ? _entryAtr * (_stage == 0 ? AtrSo1Multiplier : AtrSo2Multiplier) : _anchor * (_stage == 0 ? So1Percent : So2Percent) / 100m;
			if (candle.ClosePrice <= _anchor - distance)
			{
				var quantity = Quantity(_stage == 0 ? SafetyOrder1Usd : SafetyOrder2Usd, candle.ClosePrice);
				if (quantity > 0m) { _plannedStage = _stage + 1; MoveTo(Position + quantity); }
			}
			return;
		}
		if (Position == 0m && (!IsDateFilterEnabled || candle.OpenTime >= StartTime) && previousFast <= previousSlow && f > l)
		{
			var quantity = Quantity(BaseOrderUsd, candle.ClosePrice);
			if (quantity > 0m) { _plannedAtr = value.GetValue<decimal>(); _plannedStage = 0; MoveTo(quantity); }
		}
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed ? result.GetValue<decimal>() : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private decimal Quantity(decimal budget, decimal price)
	{
		if (price <= 0m) throw new InvalidOperationException("A positive signal close is required for quote-currency sizing.");
		var step = Security.VolumeStep.Value; var quantity = Math.Floor(budget / price / step) * step;
		if (Security.MaxVolume is decimal maximum) quantity = Math.Min(quantity, Math.Floor(maximum / step) * step);
		return quantity >= (Security.MinVolume ?? step) ? quantity : 0m;
	}

}
