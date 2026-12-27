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

/// <summary>Crypto Volatility Bitcoin Correlation with finalized data and explicit inputs.</summary>
public class CryptoVolatilityBitcoinCorrelationStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _vixFixLength;
	private readonly StrategyParam<int> _emaLength;
	private readonly StrategyParam<Security> _volatilitySecurity;
	private DateTime _lastTime;
	private Order _pending;
	private readonly Dictionary<SecurityId, ICandleMessage> _latest = new();
	private ExponentialMovingAverage _ema;
	private readonly Queue<decimal> _closes = new();
	private decimal? _previousVix, _previousExternal;

	/// <summary>Initializes the strategy parameters.</summary>
	public CryptoVolatilityBitcoinCorrelationStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_vixFixLength = Param<int>(nameof(VixFixLength), 22).SetDisplay(nameof(VixFixLength), "VixFixLength calculation length.", "Parameters");
		_emaLength = Param<int>(nameof(EmaLength), 50).SetDisplay(nameof(EmaLength), "EmaLength calculation length.", "Parameters");
		_volatilitySecurity = Param<Security>(nameof(VolatilitySecurity), null).SetDisplay(nameof(VolatilitySecurity), "Required external published input; no price proxy is selected automatically.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>VixFixLength calculation length.</summary>
	public int VixFixLength
	{
		get => _vixFixLength.Value;
		set => _vixFixLength.Value = value;
	}

	/// <summary>EmaLength calculation length.</summary>
	public int EmaLength
	{
		get => _emaLength.Value;
		set => _emaLength.Value = value;
	}

	/// <summary>Required external published input; no price proxy is selected automatically.</summary>
	public Security VolatilitySecurity
	{
		get => _volatilitySecurity.Value;
		set => _volatilitySecurity.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		RequireInput(); return [(Security, CandleType), (VolatilitySecurity, CandleType)];
	}

	private void RequireInput()
	{
		if (VolatilitySecurity is null || Security is null || string.IsNullOrWhiteSpace(VolatilitySecurity.Id) || string.Equals(VolatilitySecurity.Id, Security.Id, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("A distinct external published input security is required.");
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_latest.Clear();
		_closes.Clear(); _previousVix = _previousExternal = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || VixFixLength < 1 || EmaLength < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_ema = new ExponentialMovingAverage { Length = EmaLength };
		base.OnStarted2(time);

		RequireInput();
		SubscribeCandles(CandleType, true, VolatilitySecurity).Bind(ProcessCandle).Start();
		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || _latest.TryGetValue(candle.SecurityId, out var old) && candle.OpenTime <= old.OpenTime) return;
		_latest[candle.SecurityId] = candle;
		if (!_latest.TryGetValue(Security.Id.ToSecurityId(), out var primary) || !_latest.TryGetValue(VolatilitySecurity.Id.ToSecurityId(), out var external)
			|| primary.OpenTime != external.OpenTime || primary.OpenTime <= _lastTime) return;
		_lastTime = primary.OpenTime;
		var average = Read(_ema, primary.ClosePrice, primary.OpenTime); _closes.Enqueue(primary.ClosePrice); while (_closes.Count > VixFixLength) _closes.Dequeue();
		if (_closes.Count < VixFixLength || _closes.Max() <= 0m) return;
		var highest = _closes.Max(); var vix = 100m * (highest - primary.LowPrice) / highest;
		var rising = _previousVix is decimal v && vix > v && _previousExternal is decimal e && external.ClosePrice > e;
		_previousVix = vix; _previousExternal = external.ClosePrice;
		if (average is not decimal ema || !CanTrade()) return;
		if (Position > 0m && primary.ClosePrice < ema) MoveTo(0m);
		else if (Position == 0m && primary.ClosePrice > ema && rising) MoveTo(Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>() : null;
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
