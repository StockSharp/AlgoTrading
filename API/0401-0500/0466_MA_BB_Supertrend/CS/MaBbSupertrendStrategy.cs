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

/// <summary>MA BB Supertrend strategy.</summary>
public class MaBbSupertrendStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pFastMaLength;
	private readonly StrategyParam<int> _pBbLength;
	private readonly StrategyParam<int> _pSupertrendPeriod;
	private readonly StrategyParam<decimal> _pSupertrendFactor;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pMaRatio;
	private readonly StrategyParam<decimal> _pBbWidth;
	private SimpleMovingAverage _fast, _slow, _mean;
	private StandardDeviation _deviation;
	private SuperTrend _trend;
	private decimal? _previousDifference;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public MaBbSupertrendStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pFastMaLength = Param(nameof(FastMaLength), 89).SetGreaterThanZero()
			.SetDisplay("Fast MA Length", "Fast SMA period", "MA");
		_pBbLength = Param(nameof(BbLength), 30).SetGreaterThanZero()
			.SetDisplay("BB Length", "Bollinger Bands period", "Bollinger");
		_pSupertrendPeriod = Param(nameof(SupertrendPeriod), 20).SetGreaterThanZero()
			.SetDisplay("SuperTrend Period", "ATR period for SuperTrend", "SuperTrend");
		_pSupertrendFactor = Param(nameof(SupertrendFactor), 4m).SetDisplay("SuperTrend Factor", "ATR multiplier for SuperTrend", "SuperTrend");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		_pMaRatio = Param(nameof(MaRatio), 1.08m).SetDisplay("Ma Ratio", "Ma Ratio", "Strategy");
		_pBbWidth = Param(nameof(BbWidth), 3m).SetDisplay("Bb Width", "Bb Width", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Fast Ma Length.</summary>
	public int FastMaLength
	{
		get => _pFastMaLength.Value;
		set => _pFastMaLength.Value = value;
	}

	/// <summary>Bb Length.</summary>
	public int BbLength
	{
		get => _pBbLength.Value;
		set => _pBbLength.Value = value;
	}

	/// <summary>Supertrend Period.</summary>
	public int SupertrendPeriod
	{
		get => _pSupertrendPeriod.Value;
		set => _pSupertrendPeriod.Value = value;
	}

	/// <summary>Supertrend Factor.</summary>
	public decimal SupertrendFactor
	{
		get => _pSupertrendFactor.Value;
		set => _pSupertrendFactor.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Ma Ratio.</summary>
	public decimal MaRatio
	{
		get => _pMaRatio.Value;
		set => _pMaRatio.Value = value;
	}

	/// <summary>Bb Width.</summary>
	public decimal BbWidth
	{
		get => _pBbWidth.Value;
		set => _pBbWidth.Value = value;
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
		if (MaRatio <= 1m)
			throw new InvalidOperationException("The slow-to-fast MA ratio must exceed one.");
		_fast = new SimpleMovingAverage { Length = FastMaLength };
		_slow = new SimpleMovingAverage { Length = (int)Math.Round(FastMaLength * MaRatio, MidpointRounding.AwayFromZero) };
		_mean = new SimpleMovingAverage { Length = BbLength };
		_deviation = new StandardDeviation { Length = BbLength };
		_trend = new SuperTrend { Length = SupertrendPeriod, Multiplier = SupertrendFactor };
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
		var mean = CandleValue(_mean, candle);
		var width = CandleValue(_deviation, candle) * BbWidth;
		var trend = (SuperTrendIndicatorValue)_trend.Process(candle);
		var previous = _previousDifference;
		_previousDifference = _slow.IsFormed ? fast - slow : null;
		if (previous is null || !_mean.IsFormed || !_trend.IsFormed)
			return;
		var line = trend.ToDecimal();
		var isBuy = previous <= 0m && fast > slow && candle.ClosePrice > line;
		var isSell = previous >= 0m && fast < slow && candle.ClosePrice < line;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (candle.HighPrice >= mean + width || !trend.IsUpTrend || expired || isSell))
			target = 0m;
		if (Position < 0m && (candle.LowPrice <= mean - width || trend.IsUpTrend || expired || isBuy))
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
