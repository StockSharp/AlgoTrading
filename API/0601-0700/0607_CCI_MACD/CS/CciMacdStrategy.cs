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

/// <summary>CCI MACD</summary>
public class CciMacdStrategy : Strategy
{
	private readonly StrategyParam<int> _cciLength;
	private readonly StrategyParam<int> _macdFast;
	private readonly StrategyParam<int> _macdSlow;
	private readonly StrategyParam<int> _emaFastLength;
	private readonly StrategyParam<int> _emaSlowLength;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<decimal> _atrMultiplier;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private CommodityChannelIndex _cci;
	private ExponentialMovingAverage _macdFastAverage, _macdSlowAverage, _trendFast, _trendSlow;
	private AverageTrueRange _atr;
	private decimal? _previousCci;

	/// <summary>Initializes the strategy parameters.</summary>
	public CciMacdStrategy()
	{
		_cciLength = Param<int>(nameof(CciLength), 20).SetDisplay(nameof(CciLength), "Typical-price CCI window.", "Parameters");
		_macdFast = Param<int>(nameof(MacdFast), 12).SetDisplay(nameof(MacdFast), "Fast close EMA for MACD.", "Parameters");
		_macdSlow = Param<int>(nameof(MacdSlow), 26).SetDisplay(nameof(MacdSlow), "Slow close EMA for MACD.", "Parameters");
		_emaFastLength = Param<int>(nameof(EmaFastLength), 125).SetDisplay(nameof(EmaFastLength), "First trend EMA.", "Parameters");
		_emaSlowLength = Param<int>(nameof(EmaSlowLength), 750).SetDisplay(nameof(EmaSlowLength), "Second trend EMA.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 14).SetDisplay(nameof(AtrLength), "Wilder ATR length.", "Parameters");
		_atrMultiplier = Param<decimal>(nameof(AtrMultiplier), 2m).SetDisplay(nameof(AtrMultiplier), "Outer distance around the fast trend EMA.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Typical-price CCI window.</summary>
	public int CciLength
	{
		get => _cciLength.Value;
		set => _cciLength.Value = value;
	}

	/// <summary>Fast close EMA for MACD.</summary>
	public int MacdFast
	{
		get => _macdFast.Value;
		set => _macdFast.Value = value;
	}

	/// <summary>Slow close EMA for MACD.</summary>
	public int MacdSlow
	{
		get => _macdSlow.Value;
		set => _macdSlow.Value = value;
	}

	/// <summary>First trend EMA.</summary>
	public int EmaFastLength
	{
		get => _emaFastLength.Value;
		set => _emaFastLength.Value = value;
	}

	/// <summary>Second trend EMA.</summary>
	public int EmaSlowLength
	{
		get => _emaSlowLength.Value;
		set => _emaSlowLength.Value = value;
	}

	/// <summary>Wilder ATR length.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>Outer distance around the fast trend EMA.</summary>
	public decimal AtrMultiplier
	{
		get => _atrMultiplier.Value;
		set => _atrMultiplier.Value = value;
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
		_cci = null; _macdFastAverage = _macdSlowAverage = _trendFast = _trendSlow = null; _atr = null; _previousCci = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || CciLength < 2 || MacdFast < 1 || MacdSlow <= MacdFast || EmaFastLength < 1 || EmaSlowLength <= EmaFastLength || AtrLength < 1 || AtrMultiplier <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_cci = new() { Length = CciLength }; _macdFastAverage = new() { Length = MacdFast }; _macdSlowAverage = new() { Length = MacdSlow };
		_trendFast = new() { Length = EmaFastLength }; _trendSlow = new() { Length = EmaSlowLength }; _atr = new() { Length = AtrLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _trendFast);
			Plot(area, _trendSlow);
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
		var result = _cci.Process(new CandleIndicatorValue(_cci, candle)); decimal? cci = _cci.IsFormed && !result.IsEmpty ? result.GetValue<decimal>() : null;
		var prior = _previousCci; _previousCci = cci;
		var mf = Read(_macdFastAverage, candle.ClosePrice, candle.OpenTime); var ml = Read(_macdSlowAverage, candle.ClosePrice, candle.OpenTime);
		var fast = Read(_trendFast, candle.ClosePrice, candle.OpenTime); var slow = Read(_trendSlow, candle.ClosePrice, candle.OpenTime);
		var range = _atr.Process(new CandleIndicatorValue(_atr, candle));
		if (!CanTrade() || !_atr.IsFormed || cci is not decimal value || prior is not decimal old || mf is not decimal macdFast || ml is not decimal macdSlow || fast is not decimal f || slow is not decimal l) return;
		var atr = range.GetValue<decimal>();
		if (old <= 0m && value > 0m && macdFast > macdSlow && candle.ClosePrice > f && candle.ClosePrice > l && candle.ClosePrice < f + AtrMultiplier * atr) MoveTo(Volume);
		else if (old >= 0m && value < 0m && macdFast < macdSlow && candle.ClosePrice < f && candle.ClosePrice < l && candle.ClosePrice > f - AtrMultiplier * atr) MoveTo(-Volume);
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
