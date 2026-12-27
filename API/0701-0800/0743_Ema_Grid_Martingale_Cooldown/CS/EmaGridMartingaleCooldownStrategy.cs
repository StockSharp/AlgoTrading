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

/// <summary>Ema Grid Martingale Cooldown trading rules.</summary>
public class EmaGridMartingaleCooldownStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _fastEmaLength1;
	private readonly StrategyParam<int> _slowEmaLength1;
	private readonly StrategyParam<int> _fastEmaLength2;
	private readonly StrategyParam<int> _slowEmaLength2;
	private readonly StrategyParam<decimal> _gridStepPips;
	private readonly StrategyParam<decimal> _pipSize;
	private readonly StrategyParam<bool> _isMartingaleEnabled;
	private readonly StrategyParam<decimal> _martingaleMultiplier;
	private readonly StrategyParam<int> _maxLevels;
	private readonly StrategyParam<int> _cooldownBars;
	private readonly StrategyParam<decimal> _exitBufferPips;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previous1, _previous2;
	private int _barIndex, _closedAt, _level;
	private long _lastBuyOrder;
	private decimal _lastAddPrice;

	/// <summary>Initializes the strategy parameters.</summary>
	public EmaGridMartingaleCooldownStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_fastEmaLength1 = Param<int>(nameof(FastEmaLength1), 9).SetDisplay(nameof(FastEmaLength1), "FastEmaLength1 calculation length.", "Parameters");
		_slowEmaLength1 = Param<int>(nameof(SlowEmaLength1), 21).SetDisplay(nameof(SlowEmaLength1), "SlowEmaLength1 calculation length.", "Parameters");
		_fastEmaLength2 = Param<int>(nameof(FastEmaLength2), 20).SetDisplay(nameof(FastEmaLength2), "FastEmaLength2 calculation length.", "Parameters");
		_slowEmaLength2 = Param<int>(nameof(SlowEmaLength2), 50).SetDisplay(nameof(SlowEmaLength2), "SlowEmaLength2 calculation length.", "Parameters");
		_gridStepPips = Param<decimal>(nameof(GridStepPips), 100m).SetDisplay(nameof(GridStepPips), "GridStepPips threshold.", "Parameters");
		_pipSize = Param<decimal>(nameof(PipSize), 0m).SetDisplay(nameof(PipSize), "PipSize threshold.", "Parameters");
		_isMartingaleEnabled = Param<bool>(nameof(IsMartingaleEnabled), false).SetDisplay(nameof(IsMartingaleEnabled), "IsMartingaleEnabled switch.", "Parameters");
		_martingaleMultiplier = Param<decimal>(nameof(MartingaleMultiplier), 2m).SetDisplay(nameof(MartingaleMultiplier), "MartingaleMultiplier threshold.", "Parameters");
		_maxLevels = Param<int>(nameof(MaxLevels), 5).SetDisplay(nameof(MaxLevels), "MaxLevels calculation length.", "Parameters");
		_cooldownBars = Param<int>(nameof(CooldownBars), 10).SetDisplay(nameof(CooldownBars), "CooldownBars calculation length.", "Parameters");
		_exitBufferPips = Param<decimal>(nameof(ExitBufferPips), 20m).SetDisplay(nameof(ExitBufferPips), "ExitBufferPips threshold.", "Parameters");
		OrderRegistering += order => _pending = order;
		_closedAt = int.MinValue / 2;
		OwnTradeReceived += (_, trade) => { if (trade.Order.Side == Sides.Buy) { if (_lastBuyOrder != trade.Order.TransactionId) { _level++; _lastBuyOrder = trade.Order.TransactionId; } _lastAddPrice = trade.Trade.Price; } else if (Position == 0m) { _closedAt = _barIndex; _level = 0; } };
		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>FastEmaLength1 calculation length.</summary>
	public int FastEmaLength1
	{
		get => _fastEmaLength1.Value;
		set => _fastEmaLength1.Value = value;
	}

	/// <summary>SlowEmaLength1 calculation length.</summary>
	public int SlowEmaLength1
	{
		get => _slowEmaLength1.Value;
		set => _slowEmaLength1.Value = value;
	}

	/// <summary>FastEmaLength2 calculation length.</summary>
	public int FastEmaLength2
	{
		get => _fastEmaLength2.Value;
		set => _fastEmaLength2.Value = value;
	}

	/// <summary>SlowEmaLength2 calculation length.</summary>
	public int SlowEmaLength2
	{
		get => _slowEmaLength2.Value;
		set => _slowEmaLength2.Value = value;
	}

	/// <summary>GridStepPips threshold.</summary>
	public decimal GridStepPips
	{
		get => _gridStepPips.Value;
		set => _gridStepPips.Value = value;
	}

	/// <summary>PipSize threshold.</summary>
	public decimal PipSize
	{
		get => _pipSize.Value;
		set => _pipSize.Value = value;
	}

	/// <summary>IsMartingaleEnabled switch.</summary>
	public bool IsMartingaleEnabled
	{
		get => _isMartingaleEnabled.Value;
		set => _isMartingaleEnabled.Value = value;
	}

	/// <summary>MartingaleMultiplier threshold.</summary>
	public decimal MartingaleMultiplier
	{
		get => _martingaleMultiplier.Value;
		set => _martingaleMultiplier.Value = value;
	}

	/// <summary>MaxLevels calculation length.</summary>
	public int MaxLevels
	{
		get => _maxLevels.Value;
		set => _maxLevels.Value = value;
	}

	/// <summary>CooldownBars calculation length.</summary>
	public int CooldownBars
	{
		get => _cooldownBars.Value;
		set => _cooldownBars.Value = value;
	}

	/// <summary>ExitBufferPips threshold.</summary>
	public decimal ExitBufferPips
	{
		get => _exitBufferPips.Value;
		set => _exitBufferPips.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previous1 = _previous2 = null; _barIndex = _level = 0; _closedAt = int.MinValue / 2; _lastBuyOrder = 0; _lastAddPrice = 0m;
		_priceArea = null;
		_indicators.Clear();
		_entryPrice = _filledPosition = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaLength1 < 1 || SlowEmaLength1 < 1 || FastEmaLength2 < 1 || SlowEmaLength2 < 1 || GridStepPips <= 0m || PipSize < 0m || MartingaleMultiplier < 1m || MartingaleMultiplier > 10m || MaxLevels < 1 || MaxLevels > 20 || CooldownBars < 0 || ExitBufferPips < 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = _priceArea = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		_barIndex++;
		var fast1 = Ema("fast1", FastEmaLength1, candle.ClosePrice, candle.OpenTime); var slow1 = Ema("slow1", SlowEmaLength1, candle.ClosePrice, candle.OpenTime); var fast2 = Ema("fast2", FastEmaLength2, candle.ClosePrice, candle.OpenTime); var slow2 = Ema("slow2", SlowEmaLength2, candle.ClosePrice, candle.OpenTime);
		if (fast1 is null || slow1 is null || fast2 is null || slow2 is null) return;
		var cross = _previous1 <= 0m && fast1 > slow1 && _previous2 <= 0m && fast2 > slow2; _previous1 = fast1 - slow1; _previous2 = fast2 - slow2;
		if (!CanTrade()) return;
		var pip = PipSize > 0m ? PipSize : Security.PriceStep ?? 0.01m;
		if (Position > 0m && candle.ClosePrice >= _entryPrice + ExitBufferPips * pip) { MoveTo(0m); return; }
		if (Position == 0m && (!cross || _barIndex - _closedAt <= CooldownBars) || Position > 0m && (_level >= MaxLevels || candle.ClosePrice > _lastAddPrice - GridStepPips * pip)) return;
		var maximum = Security.MaxVolume ?? 1000000m; var quantity = Math.Min(Volume, maximum);
		if (IsMartingaleEnabled) for (var i = 0; i < _level; i++) quantity = Math.Min(quantity, maximum / MartingaleMultiplier) * MartingaleMultiplier;
		var step = Security.VolumeStep ?? 0.001m; quantity = Math.Floor(quantity / step) * step;
		if (quantity >= (Security.MinVolume ?? step)) BuyMarket(quantity);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>(null) : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private decimal _entryPrice;
	private decimal _filledPosition;

	private void TrackFill(Subscription subscription, MyTrade trade)
	{
		var current = Position;
		if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition)) _entryPrice = trade.Trade.Price;
		else if (Math.Abs(current) > Math.Abs(_filledPosition)) _entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
		_filledPosition = current;
	}

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private IChartArea _priceArea;
	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (_indicators.TryGetValue(key, out var indicator))
			return indicator;

		indicator = create();
		_indicators.Add(key, indicator);
		if (_priceArea is { } area && key is "fast1" or "fast2" or "slow1" or "slow2")
		{
			var line = DrawIndicator(area, indicator);
			indicator.Changed += (_, value) =>
			{
				var data = area.Chart.CreateData();
				data.Group(value.Time).Add(line, value);
				area.Chart.Draw(data);
			};
		}
		return indicator;
	}

}
