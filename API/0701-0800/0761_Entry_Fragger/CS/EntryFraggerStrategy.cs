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

/// <summary>Entry Fragger strategy.</summary>
public class EntryFraggerStrategy : Strategy
{
	private readonly StrategyParam<int> _pBuySignalAccuracy;
	private readonly StrategyParam<int> _pSellSignalAccuracy;
	private readonly StrategyParam<int> _pEmaPeriod;
	private readonly StrategyParam<int> _pDeviationPeriod;
	private readonly StrategyParam<bool> _pIsReverseEnabled;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _ema;
	private StandardDeviation _deviation;
	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;
	private int _redCount;
	private int _greenCount;
	private decimal? _previousEma;

	/// <summary>Initializes the strategy parameters.</summary>
	public EntryFraggerStrategy()
	{
		_pBuySignalAccuracy = Param(nameof(BuySignalAccuracy), 2).SetGreaterThanZero()
			.SetDisplay("Buy Signal Accuracy", "Buy Signal Accuracy", "Strategy");
		_pSellSignalAccuracy = Param(nameof(SellSignalAccuracy), 2).SetGreaterThanZero()
			.SetDisplay("Sell Signal Accuracy", "Sell Signal Accuracy", "Strategy");
		_pEmaPeriod = Param(nameof(EmaPeriod), 50).SetGreaterThanZero()
			.SetDisplay("Ema Period", "Ema Period", "Strategy");
		_pDeviationPeriod = Param(nameof(DeviationPeriod), 20).SetGreaterThanZero()
			.SetDisplay("Deviation Period", "Deviation Period", "Strategy");
		_pIsReverseEnabled = Param(nameof(IsReverseEnabled), true)
			.SetDisplay("Is Reverse Enabled", "Is Reverse Enabled", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame())
			.SetDisplay("Candle Type", "Candle Type", "Strategy");
	}

	/// <summary>Buy Signal Accuracy.</summary>
	public int BuySignalAccuracy
	{
		get => _pBuySignalAccuracy.Value;
		set => _pBuySignalAccuracy.Value = value;
	}

	/// <summary>Sell Signal Accuracy.</summary>
	public int SellSignalAccuracy
	{
		get => _pSellSignalAccuracy.Value;
		set => _pSellSignalAccuracy.Value = value;
	}

	/// <summary>Ema Period.</summary>
	public int EmaPeriod
	{
		get => _pEmaPeriod.Value;
		set => _pEmaPeriod.Value = value;
	}

	/// <summary>Deviation Period.</summary>
	public int DeviationPeriod
	{
		get => _pDeviationPeriod.Value;
		set => _pDeviationPeriod.Value = value;
	}

	/// <summary>Is Reverse Enabled.</summary>
	public bool IsReverseEnabled
	{
		get => _pIsReverseEnabled.Value;
		set => _pIsReverseEnabled.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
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
		_bars.Clear();
		_lastTime = default;
		_pendingOrder = null;
		_capacity = 0;
		_redCount = default;
		_greenCount = default;
		_previousEma = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_capacity = Math.Max(8, new[] { BuySignalAccuracy, SellSignalAccuracy, EmaPeriod, DeviationPeriod }.Max() * 3 + 8);
		_ema = new ExponentialMovingAverage { Length = EmaPeriod };
		_deviation = new StandardDeviation { Length = DeviationPeriod };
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
		_bars.Add(candle);
		if (_bars.Count > _capacity)
			_bars.RemoveAt(0);
		var ema = CandleValue(_ema, candle);
		var deviation = CandleValue(_deviation, candle);
		var previousEma = _previousEma;
		if (_ema.IsFormed)
			_previousEma = ema;
		var red = _redCount;
		var green = _greenCount;
		_redCount = candle.ClosePrice < candle.OpenPrice ? red + 1 : 0;
		_greenCount = candle.ClosePrice > candle.OpenPrice ? green + 1 : 0;
		if (!_ema.IsFormed || !_deviation.IsFormed || previousEma is null || _bars.Count < 2 || !CanTrade)
			return;
		var cloud = ema + deviation / 4m;
		var previous = _bars[^2];
		var side = red >= BuySignalAccuracy && previous.ClosePrice < previousEma && candle.ClosePrice > candle.OpenPrice && candle.ClosePrice > cloud ? 1
			: green >= SellSignalAccuracy && previous.ClosePrice > previous.OpenPrice && candle.ClosePrice < candle.OpenPrice && candle.ClosePrice > cloud ? -1 : 0;
		if (side == 0)
			return;
		var target = side * Volume;
		if (!IsReverseEnabled && Position != 0m && Math.Sign(Position) != side)
			target = 0m;
		ApplyTarget(target);
	}
}
