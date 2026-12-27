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

/// <summary>Averaging Down strategy.</summary>
public class AveragingDownStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pEmaLength;
	private readonly StrategyParam<int> _pAtrLength;
	private readonly StrategyParam<decimal> _pAtrMultiplier;
	private readonly StrategyParam<decimal> _pTpPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pBaseDeviationPercent;
	private readonly StrategyParam<decimal> _pStepScale;
	private readonly StrategyParam<decimal> _pDcaSizeMultiplier;
	private readonly StrategyParam<int> _pMaxDcaLevels;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private int _level, _cooldown;
	private decimal _lastFill;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AveragingDownStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pEmaLength = Param(nameof(EmaLength), 50).SetGreaterThanZero()
			.SetDisplay("EMA Length", "EMA period", "Indicators");
		_pAtrLength = Param(nameof(AtrLength), 14).SetGreaterThanZero()
			.SetDisplay("ATR Length", "ATR period", "Indicators");
		_pAtrMultiplier = Param(nameof(AtrMultiplier), 2m).SetDisplay("ATR Multiplier", "ATR band multiplier", "Indicators");
		_pTpPercent = Param(nameof(TpPercent), 2m).SetDisplay("TP %", "Take profit percent", "Trading");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pBaseDeviationPercent = Param(nameof(BaseDeviationPercent), 1m).SetDisplay("Base Deviation Percent", "Base Deviation Percent", "Strategy");
		_pStepScale = Param(nameof(StepScale), 1.5m).SetDisplay("Step Scale", "Step Scale", "Strategy");
		_pDcaSizeMultiplier = Param(nameof(DcaSizeMultiplier), 2m).SetDisplay("Dca Size Multiplier", "Dca Size Multiplier", "Strategy");
		_pMaxDcaLevels = Param(nameof(MaxDcaLevels), 3).SetDisplay("Max Dca Levels", "Max Dca Levels", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
		OwnTradeReceived += (_, fill) => _lastFill = fill.Trade.Price;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Ema Length.</summary>
	public int EmaLength
	{
		get => _pEmaLength.Value;
		set => _pEmaLength.Value = value;
	}

	/// <summary>Atr Length.</summary>
	public int AtrLength
	{
		get => _pAtrLength.Value;
		set => _pAtrLength.Value = value;
	}

	/// <summary>Atr Multiplier.</summary>
	public decimal AtrMultiplier
	{
		get => _pAtrMultiplier.Value;
		set => _pAtrMultiplier.Value = value;
	}

	/// <summary>Tp Percent.</summary>
	public decimal TpPercent
	{
		get => _pTpPercent.Value;
		set => _pTpPercent.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Base Deviation Percent.</summary>
	public decimal BaseDeviationPercent
	{
		get => _pBaseDeviationPercent.Value;
		set => _pBaseDeviationPercent.Value = value;
	}

	/// <summary>Step Scale.</summary>
	public decimal StepScale
	{
		get => _pStepScale.Value;
		set => _pStepScale.Value = value;
	}

	/// <summary>Dca Size Multiplier.</summary>
	public decimal DcaSizeMultiplier
	{
		get => _pDcaSizeMultiplier.Value;
		set => _pDcaSizeMultiplier.Value = value;
	}

	/// <summary>Max Dca Levels.</summary>
	public int MaxDcaLevels
	{
		get => _pMaxDcaLevels.Value;
		set => _pMaxDcaLevels.Value = value;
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
		_level = _cooldown = 0;
		_lastFill = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_ema = new ExponentialMovingAverage { Length = EmaLength };
		_atr = new AverageTrueRange { Length = AtrLength };
		if (AtrMultiplier <= 0m || TpPercent <= 0m || BaseDeviationPercent <= 0m || StepScale < 1m || DcaSizeMultiplier <= 0m || MaxDcaLevels < 0 || CooldownBars < 0)
			throw new InvalidOperationException("Invalid band, take-profit, averaging or cooldown parameters.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _ema);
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
		var ema = CandleValue(_ema, candle);
		var atr = CandleValue(_atr, candle);
		if (!_ema.IsFormed || !_atr.IsFormed)
			return;
		if (_cooldown > 0)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? candle.ClosePrice >= _entryPrice * (1m + TpPercent / 100m) : candle.ClosePrice <= _entryPrice * (1m - TpPercent / 100m))
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
				return;
			}
			var deviation = BaseDeviationPercent * (decimal)Math.Pow((double)StepScale, _level) / 100m;
			if (_level >= MaxDcaLevels || !(Position > 0m ? candle.ClosePrice <= _lastFill * (1m - deviation) : candle.ClosePrice >= _lastFill * (1m + deviation)))
				return;
			var step = Security.VolumeStep ?? 1m;
			var quantity = Math.Floor(Volume * (decimal)Math.Pow((double)DcaSizeMultiplier, _level + 1) / step) * step;
			if (Security.MaxVolume is decimal maximum)
				quantity = Math.Min(quantity, Math.Floor(maximum / step) * step);
			if (quantity < (Security.MinVolume ?? step))
				return;
			ApplyTarget(Position + Math.Sign(Position) * quantity);
			_level++;
			return;
		}
		if (_cooldown > 0)
			return;
		var direction = candle.ClosePrice > ema + atr * AtrMultiplier ? 1 : candle.ClosePrice < ema - atr * AtrMultiplier ? -1 : 0;
		if (direction != 0)
		{
			_level = 0;
			ApplyTarget(direction * Volume);
		}
	}

}
