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

/// <summary>Chandelier Exit with 200 EMA Filter Strategy</summary>
public class ChandelierExitWith200EmaFilterStrategy : Strategy
{
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<decimal> _atrMultiplier;
	private readonly StrategyParam<bool> _isCloseExtremums;
	private readonly StrategyParam<int> _emaLength;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private readonly Queue<(decimal high, decimal low, decimal close)> _prices = new();
	private decimal? _previousClose, _longStop, _shortStop;
	private int _direction;

	/// <summary>Initializes the strategy parameters.</summary>
	public ChandelierExitWith200EmaFilterStrategy()
	{
		_atrPeriod = Param<int>(nameof(AtrPeriod), 22).SetDisplay(nameof(AtrPeriod), "ATR and extremum window.", "Parameters");
		_atrMultiplier = Param<decimal>(nameof(AtrMultiplier), 3m).SetDisplay(nameof(AtrMultiplier), "ATR Chandelier distance.", "Parameters");
		_isCloseExtremums = Param<bool>(nameof(IsCloseExtremums), true).SetDisplay(nameof(IsCloseExtremums), "Use closes for rolling extremes, otherwise high and low.", "Parameters");
		_emaLength = Param<int>(nameof(EmaLength), 200).SetDisplay(nameof(EmaLength), "Trend-confirmation EMA.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>ATR and extremum window.</summary>
	public int AtrPeriod
	{
		get => _atrPeriod.Value;
		set => _atrPeriod.Value = value;
	}

	/// <summary>ATR Chandelier distance.</summary>
	public decimal AtrMultiplier
	{
		get => _atrMultiplier.Value;
		set => _atrMultiplier.Value = value;
	}

	/// <summary>Use closes for rolling extremes, otherwise high and low.</summary>
	public bool IsCloseExtremums
	{
		get => _isCloseExtremums.Value;
		set => _isCloseExtremums.Value = value;
	}

	/// <summary>Trend-confirmation EMA.</summary>
	public int EmaLength
	{
		get => _emaLength.Value;
		set => _emaLength.Value = value;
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
		_ema = null; _atr = null; _prices.Clear(); _previousClose = _longStop = _shortStop = null; _direction = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || AtrPeriod < 1 || AtrMultiplier <= 0m || EmaLength < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_ema = new() { Length = EmaLength }; _atr = new() { Length = AtrPeriod };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _ema);
			Plot(CreateChartArea(), _atr);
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
		var ema = Read(_ema, candle.ClosePrice, candle.OpenTime); var output = _atr.Process(new CandleIndicatorValue(_atr, candle));
		var previousClose = _previousClose; _previousClose = candle.ClosePrice;
		_prices.Enqueue((candle.HighPrice, candle.LowPrice, candle.ClosePrice)); while (_prices.Count > AtrPeriod) _prices.Dequeue();
		if (!_atr.IsFormed || _prices.Count != AtrPeriod) return;
		var distance = AtrMultiplier * output.GetValue<decimal>(); var priorLong = _longStop; var priorShort = _shortStop; var priorDirection = _direction;
		var longStop = _prices.Max(v => IsCloseExtremums ? v.close : v.high) - distance;
		var shortStop = _prices.Min(v => IsCloseExtremums ? v.close : v.low) + distance;
		if (priorLong is decimal pl && previousClose > pl) longStop = Math.Max(longStop, pl);
		if (priorShort is decimal ps && previousClose < ps) shortStop = Math.Min(shortStop, ps);
		if (priorShort is decimal upper && candle.ClosePrice > upper) _direction = 1;
		else if (priorLong is decimal lower && candle.ClosePrice < lower) _direction = -1;
		_longStop = longStop; _shortStop = shortStop;
		if (!CanTrade() || ema is not decimal trend || _direction == priorDirection || _direction == 0) return;
		MoveTo(_direction > 0 && candle.ClosePrice > trend ? Volume : _direction < 0 && candle.ClosePrice < trend ? -Volume : 0m);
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
