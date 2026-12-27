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

/// <summary>Baseline2 strategy.</summary>
public class Baseline2Strategy : Strategy
{
	private readonly StrategyParam<int> _pFastEmaLength;
	private readonly StrategyParam<int> _pSlowEmaLength;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pSupportLength;
	private readonly StrategyParam<int> _pVolumeLength;
	private readonly StrategyParam<int> _pAdxLength;
	private readonly StrategyParam<int> _pAtrLength;
	private readonly StrategyParam<decimal> _pStopAtrMultiplier;
	private readonly StrategyParam<decimal> _pTakeAtrMultiplier;
	private readonly Queue<(decimal high, decimal low)> _range = new();
	private decimal _entryAtr;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private RelativeStrengthIndex _rsi;
	private SimpleMovingAverage _volume;
	private AverageDirectionalIndex _adx;
	private AverageTrueRange _atr;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public Baseline2Strategy()
	{
		_pFastEmaLength = Param(nameof(FastEmaLength), 9).SetGreaterThanZero()
			.SetDisplay("Fast EMA", "Fast EMA period", "Indicators");
		_pSlowEmaLength = Param(nameof(SlowEmaLength), 21).SetGreaterThanZero()
			.SetDisplay("Slow EMA", "Slow EMA period", "Indicators");
		_pRsiLength = Param(nameof(RsiLength), 14).SetGreaterThanZero()
			.SetDisplay("RSI Length", "RSI period", "Indicators");
		_pCooldownBars = Param(nameof(CooldownBars), 350).SetDisplay("Cooldown Bars", "Bars between trades", "Trading");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pSupportLength = Param(nameof(SupportLength), 20).SetDisplay("Support Length", "Support Length", "Strategy");
		_pVolumeLength = Param(nameof(VolumeLength), 20).SetDisplay("Volume Length", "Volume Length", "Strategy");
		_pAdxLength = Param(nameof(AdxLength), 14).SetDisplay("Adx Length", "Adx Length", "Strategy");
		_pAtrLength = Param(nameof(AtrLength), 14).SetDisplay("Atr Length", "Atr Length", "Strategy");
		_pStopAtrMultiplier = Param(nameof(StopAtrMultiplier), 1.5m).SetDisplay("Stop Atr Multiplier", "Stop Atr Multiplier", "Strategy");
		_pTakeAtrMultiplier = Param(nameof(TakeAtrMultiplier), 3m).SetDisplay("Take Atr Multiplier", "Take Atr Multiplier", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
	}

	/// <summary>Fast Ema Length.</summary>
	public int FastEmaLength
	{
		get => _pFastEmaLength.Value;
		set => _pFastEmaLength.Value = value;
	}

	/// <summary>Slow Ema Length.</summary>
	public int SlowEmaLength
	{
		get => _pSlowEmaLength.Value;
		set => _pSlowEmaLength.Value = value;
	}

	/// <summary>Rsi Length.</summary>
	public int RsiLength
	{
		get => _pRsiLength.Value;
		set => _pRsiLength.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Support Length.</summary>
	public int SupportLength
	{
		get => _pSupportLength.Value;
		set => _pSupportLength.Value = value;
	}

	/// <summary>Volume Length.</summary>
	public int VolumeLength
	{
		get => _pVolumeLength.Value;
		set => _pVolumeLength.Value = value;
	}

	/// <summary>Adx Length.</summary>
	public int AdxLength
	{
		get => _pAdxLength.Value;
		set => _pAdxLength.Value = value;
	}

	/// <summary>Atr Length.</summary>
	public int AtrLength
	{
		get => _pAtrLength.Value;
		set => _pAtrLength.Value = value;
	}

	/// <summary>Stop Atr Multiplier.</summary>
	public decimal StopAtrMultiplier
	{
		get => _pStopAtrMultiplier.Value;
		set => _pStopAtrMultiplier.Value = value;
	}

	/// <summary>Take Atr Multiplier.</summary>
	public decimal TakeAtrMultiplier
	{
		get => _pTakeAtrMultiplier.Value;
		set => _pTakeAtrMultiplier.Value = value;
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
		_range.Clear();
		_entryAtr = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_fast = new ExponentialMovingAverage { Length = FastEmaLength };
		_slow = new ExponentialMovingAverage { Length = SlowEmaLength };
		_rsi = new RelativeStrengthIndex { Length = RsiLength };
		_volume = new SimpleMovingAverage { Length = VolumeLength };
		_adx = new AverageDirectionalIndex { Length = AdxLength };
		_atr = new AverageTrueRange { Length = AtrLength };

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
			Plot(CreateChartArea(), _rsi);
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
		var rsi = CandleValue(_rsi, candle);
		var volume = NumberValue(_volume, candle.TotalVolume, candle.OpenTime);
		var adx = ((IAverageDirectionalIndexValue)_adx.Process(candle)).MovingAverage ?? 0m;
		var atr = CandleValue(_atr, candle);
		var resistance = _range.Count == SupportLength ? _range.Max(value => value.high) : decimal.MaxValue;
		var support = _range.Count == SupportLength ? _range.Min(value => value.low) : decimal.MinValue;
		var hasRange = _range.Count == SupportLength;
		_range.Enqueue((candle.HighPrice, candle.LowPrice));
		if (_range.Count > SupportLength)
			_range.Dequeue();
		if (!_fast.IsFormed || !_slow.IsFormed || !_rsi.IsFormed || !_volume.IsFormed || !_adx.IsFormed || !_atr.IsFormed)
			return;
		if (!hasRange)
			return;
		var active = candle.TotalVolume > volume && adx > 15m;
		var isBuy = active && candle.LowPrice <= support && fast > slow && rsi > 50m;
		var isSell = active && candle.HighPrice >= resistance && fast < slow && rsi < 45m;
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
		if (Position > 0m && (candle.ClosePrice <= _entryPrice - _entryAtr * StopAtrMultiplier || candle.ClosePrice >= _entryPrice + _entryAtr * TakeAtrMultiplier || expired || isSell))
			target = 0m;
		if (Position < 0m && (candle.ClosePrice >= _entryPrice + _entryAtr * StopAtrMultiplier || candle.ClosePrice <= _entryPrice - _entryAtr * TakeAtrMultiplier || expired || isBuy))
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
				_entryAtr = atr;
			}
			_cooldown = CooldownBars;
		}
	}

}
