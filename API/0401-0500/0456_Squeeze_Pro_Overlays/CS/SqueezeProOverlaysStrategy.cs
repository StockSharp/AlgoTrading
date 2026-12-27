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
/// <summary>Squeeze Pro Overlays strategy.</summary>
public class SqueezeProOverlaysStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pSqueezeLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<decimal> _pBbMultiplier;
	private readonly StrategyParam<decimal> _pKeltnerNarrow;
	private readonly StrategyParam<decimal> _pKeltnerMedium;
	private readonly StrategyParam<decimal> _pKeltnerWide;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private LinearRegSlope _slope;
	private int _cooldown;
	private enum SqueezeLevels
	{
		None,
		Wide,
		Medium,
		Narrow
	}

	private SqueezeLevels _squeeze;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public SqueezeProOverlaysStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSqueezeLength = Param(nameof(SqueezeLength), 20).SetGreaterThanZero().SetDisplay("Squeeze Length", "Calculation length", "Squeeze");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pBbMultiplier = Param(nameof(BbMultiplier), 2m).SetDisplay("Bb Multiplier", "Bb Multiplier", "Strategy");
		_pKeltnerNarrow = Param(nameof(KeltnerNarrow), 1m).SetDisplay("Keltner Narrow", "Keltner Narrow", "Strategy");
		_pKeltnerMedium = Param(nameof(KeltnerMedium), 1.5m).SetDisplay("Keltner Medium", "Keltner Medium", "Strategy");
		_pKeltnerWide = Param(nameof(KeltnerWide), 2m).SetDisplay("Keltner Wide", "Keltner Wide", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Squeeze Length.</summary>
	public int SqueezeLength { get => _pSqueezeLength.Value; set => _pSqueezeLength.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Bb Multiplier.</summary>
	public decimal BbMultiplier { get => _pBbMultiplier.Value; set => _pBbMultiplier.Value = value; }
	/// <summary>Keltner Narrow.</summary>
	public decimal KeltnerNarrow { get => _pKeltnerNarrow.Value; set => _pKeltnerNarrow.Value = value; }
	/// <summary>Keltner Medium.</summary>
	public decimal KeltnerMedium { get => _pKeltnerMedium.Value; set => _pKeltnerMedium.Value = value; }
	/// <summary>Keltner Wide.</summary>
	public decimal KeltnerWide { get => _pKeltnerWide.Value; set => _pKeltnerWide.Value = value; }
	/// <summary>Most recent three-channel contraction classification.</summary>
	public string LastSqueezeLevel => _squeeze.ToString();

	/// <inheritdoc/>
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => Security is null ? [] : [(Security, CandleType)];
	/// <inheritdoc/>
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_mean = null;
		_deviation = null;
		_ema = null;
		_atr = null;
		_slope = null;
		_cooldown = 0;
		_squeeze = SqueezeLevels.None;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_mean = new SimpleMovingAverage
		{
			Length = SqueezeLength
		};
		_deviation = new StandardDeviation
		{
			Length = SqueezeLength
		};
		_ema = new ExponentialMovingAverage
		{
			Length = SqueezeLength
		};
		_atr = new AverageTrueRange
		{
			Length = SqueezeLength
		};
		_slope = new LinearRegSlope
		{
			Length = SqueezeLength
		};
		if (BbMultiplier <= 0m || KeltnerNarrow <= 0m || KeltnerMedium <= KeltnerNarrow || KeltnerWide <= KeltnerMedium)
			throw new InvalidOperationException("Keltner widths must be positive and strictly increasing.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _mean);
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

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading() && (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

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
		var mean = CandleValue(_mean, candle);
		var deviation = CandleValue(_deviation, candle);
		var ema = CandleValue(_ema, candle);
		var atr = CandleValue(_atr, candle);
		var slope = CandleValue(_slope, candle);
		if (!_mean.IsFormed || !_deviation.IsFormed || !_ema.IsFormed || !_atr.IsFormed || !_slope.IsFormed)
			return;
		bool Inside(decimal width) => mean + BbMultiplier * deviation < ema + width * atr && mean - BbMultiplier * deviation > ema - width * atr;
		var previous = _squeeze;
		_squeeze = Inside(KeltnerNarrow) ? SqueezeLevels.Narrow : Inside(KeltnerMedium) ? SqueezeLevels.Medium : Inside(KeltnerWide) ? SqueezeLevels.Wide : SqueezeLevels.None;
		var released = previous != SqueezeLevels.None && _squeeze == SqueezeLevels.None;
		TradeSignals(released && slope > 0m, released && slope < 0m, released && slope < 0m, released && slope > 0m);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		var direction = buy ? 1 : sell ? -1 : 0;
		if (!cooling && direction != 0 && Math.Sign(Position) != direction)
		{
			ApplyTarget(direction * Volume);
			_cooldown = CooldownBars;
			return;
		}

		if (Position > 0m && closeLong || Position < 0m && closeShort)
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
		}
	}
}
