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

/// <summary>Combo 2/20 EMA & CCI Strategy</summary>
public class Combo220EmaCciStrategy : Strategy
{
	private readonly StrategyParam<int> _fastEmaLength;
	private readonly StrategyParam<int> _slowEmaLength;
	private readonly StrategyParam<int> _cciLength;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _fast, _slow;
	private CommodityChannelIndex _cci;

	/// <summary>Initializes the strategy parameters.</summary>
	public Combo220EmaCciStrategy()
	{
		_fastEmaLength = Param<int>(nameof(FastEmaLength), 2).SetDisplay(nameof(FastEmaLength), "Fast EMA length.", "Parameters");
		_slowEmaLength = Param<int>(nameof(SlowEmaLength), 20).SetDisplay(nameof(SlowEmaLength), "Slow EMA length.", "Parameters");
		_cciLength = Param<int>(nameof(CciLength), 20).SetDisplay(nameof(CciLength), "Typical-price CCI window.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Fast EMA length.</summary>
	public int FastEmaLength
	{
		get => _fastEmaLength.Value;
		set => _fastEmaLength.Value = value;
	}

	/// <summary>Slow EMA length.</summary>
	public int SlowEmaLength
	{
		get => _slowEmaLength.Value;
		set => _slowEmaLength.Value = value;
	}

	/// <summary>Typical-price CCI window.</summary>
	public int CciLength
	{
		get => _cciLength.Value;
		set => _cciLength.Value = value;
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
		_fast = _slow = null; _cci = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || FastEmaLength < 1 || SlowEmaLength <= FastEmaLength || CciLength < 2)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_fast = new() { Length = FastEmaLength }; _slow = new() { Length = SlowEmaLength }; _cci = new() { Length = CciLength };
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
			Plot(CreateChartArea(), _cci);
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
		var fast = Read(_fast, candle.ClosePrice, candle.OpenTime); var slow = Read(_slow, candle.ClosePrice, candle.OpenTime);
		var result = _cci.Process(new CandleIndicatorValue(_cci, candle));
		if (!CanTrade() || !_cci.IsFormed || result.IsEmpty || fast is not decimal f || slow is not decimal l) return;
		var cci = result.GetValue<decimal>(); MoveTo(f > l && cci > 0m ? Volume : f < l && cci < 0m ? -Volume : 0m);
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

}
