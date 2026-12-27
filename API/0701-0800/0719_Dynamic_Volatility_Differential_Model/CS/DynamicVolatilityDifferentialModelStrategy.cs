namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Dynamic Volatility Differential Model trading rules.</summary>
public class DynamicVolatilityDifferentialModelStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _length;
	private readonly StrategyParam<decimal> _stdevMultiplier;
	private readonly StrategyParam<Security> _volatilitySecurity;
	private readonly StrategyParam<string> _volatilitySymbol;
	private readonly StrategyParam<int> _annualizationPeriods;
	private DateTime _lastTime;
	private Order _pending;
	private readonly Dictionary<SecurityId, ICandleMessage> _latest = new();
	private decimal? _previousPrice;
	private decimal? _previousSpread;

	/// <summary>Initializes the strategy parameters.</summary>
	public DynamicVolatilityDifferentialModelStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_length = Param<int>(nameof(Length), 5).SetDisplay(nameof(Length), "Length calculation length.", "Parameters");
		_stdevMultiplier = Param<decimal>(nameof(StdevMultiplier), 7.1m).SetDisplay(nameof(StdevMultiplier), "StdevMultiplier threshold.", "Parameters");
		_volatilitySecurity = Param<Security>(nameof(VolatilitySecurity), null).SetDisplay(nameof(VolatilitySecurity), "Required external published input; no price proxy is selected automatically.", "Parameters");
		_volatilitySymbol = Param<string>(nameof(VolatilitySymbol), "TVC:VIX").SetDisplay(nameof(VolatilitySymbol), "VolatilitySymbol selection.", "Parameters");
		_annualizationPeriods = Param<int>(nameof(AnnualizationPeriods), 105120).SetDisplay(nameof(AnnualizationPeriods), "Return observations per year; 365 continuous days at the default five-minute interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Length calculation length.</summary>
	public int Length
	{
		get => _length.Value;
		set => _length.Value = value;
	}

	/// <summary>StdevMultiplier threshold.</summary>
	public decimal StdevMultiplier
	{
		get => _stdevMultiplier.Value;
		set => _stdevMultiplier.Value = value;
	}

	/// <summary>Required external published input; no price proxy is selected automatically.</summary>
	public Security VolatilitySecurity
	{
		get => _volatilitySecurity.Value;
		set => _volatilitySecurity.Value = value;
	}

	/// <summary>VolatilitySymbol selection.</summary>
	public string VolatilitySymbol
	{
		get => _volatilitySymbol.Value;
		set => _volatilitySymbol.Value = value;
	}

	/// <summary>Return observations per year; 365 continuous days at the default five-minute interval.</summary>
	public int AnnualizationPeriods
	{
		get => _annualizationPeriods.Value;
		set => _annualizationPeriods.Value = value;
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
		_previousPrice = _previousSpread = null;
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || Length < 2 || StdevMultiplier <= 0m || AnnualizationPeriods < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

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
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || _latest.TryGetValue(candle.SecurityId, out var old) && candle.OpenTime <= old.OpenTime) return;
		_latest[candle.SecurityId] = candle;
		if (!_latest.TryGetValue(Security.Id.ToSecurityId(), out var primary) || !_latest.TryGetValue(VolatilitySecurity.Id.ToSecurityId(), out var external)
			|| primary.OpenTime != external.OpenTime || primary.OpenTime <= _lastTime) return;
		_lastTime = primary.OpenTime;
		var priorPrice = _previousPrice; _previousPrice = primary.ClosePrice; if (priorPrice is not > 0m || primary.ClosePrice <= 0m) return;
		var returns = Window("returns", Convert.ToDecimal(Math.Log((double)(primary.ClosePrice / priorPrice.Value))), Length); if (returns.Count < Length) return;
		var historical = 100m * Convert.ToDecimal(Math.Sqrt(AnnualizationPeriods)) * Sd(returns); var spread = external.ClosePrice - historical;
		_windows.TryGetValue("spread", out var priorSpreads); var threshold = priorSpreads?.Count == Length ? Sd(priorSpreads) * StdevMultiplier : (decimal?)null;
		var before = _previousSpread; _previousSpread = spread; Window("spread", spread, Length);
		if (!CanTrade() || threshold is null || before is null) return;
		if (Position > 0m && before >= 0m && spread < 0m || Position < 0m && before <= 0m && spread > 0m) MoveTo(0m);
		else if (Position == 0m && spread > threshold) MoveTo(Volume);
		else if (Position == 0m && spread < -threshold) MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

	private static decimal Sd(IReadOnlyList<decimal> values)
	{
		var mean = values.Average();
		return (decimal)Math.Sqrt((double)(values.Sum(v => (v - mean) * (v - mean)) / values.Count));
	}

}
