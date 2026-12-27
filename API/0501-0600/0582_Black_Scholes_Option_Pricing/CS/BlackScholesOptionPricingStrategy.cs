namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Derivatives;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>European Black-Scholes calculator driven by finished underlying candles.</summary>
public class BlackScholesOptionPricingStrategy : Strategy
{
	private readonly StrategyParam<decimal> _strikePrice;
	private readonly StrategyParam<decimal> _volatility;
	private readonly StrategyParam<int> _daysToExpiry;
	private readonly StrategyParam<DateTime?> _expiryTime;
	private readonly StrategyParam<OptionTypes> _optionType;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime? _expiry;
	private DateTime _lastTime;

	/// <summary>Latest theoretical value; this calculator never places orders.</summary>
	public decimal? LastOptionPrice { get; private set; }

	/// <summary>Positive European option strike.</summary>
	public decimal StrikePrice
	{
		get => _strikePrice.Value;
		set => _strikePrice.Value = value;
	}

	/// <summary>Annual volatility as a fraction.</summary>
	public decimal Volatility
	{
		get => _volatility.Value;
		set => _volatility.Value = value;
	}

	/// <summary>Fallback calendar days from the first historical candle to expiry.</summary>
	public int DaysToExpiry
	{
		get => _daysToExpiry.Value;
		set => _daysToExpiry.Value = value;
	}

	/// <summary>Explicit UTC expiry; when absent, the first historical candle anchors DaysToExpiry.</summary>
	public DateTime? ExpiryTime
	{
		get => _expiryTime.Value;
		set => _expiryTime.Value = value;
	}

	/// <summary>European call or put payoff.</summary>
	public OptionTypes OptionType
	{
		get => _optionType.Value;
		set => _optionType.Value = value;
	}

	/// <summary>Finished underlying candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Initializes the documented option parameters.</summary>
	public BlackScholesOptionPricingStrategy()
	{
		_strikePrice = Param<decimal>(nameof(StrikePrice), 100m)
			.SetDisplay(nameof(StrikePrice), "Positive European option strike.", "Parameters");
		_volatility = Param<decimal>(nameof(Volatility), 0.2m)
			.SetDisplay(nameof(Volatility), "Annual volatility as a fraction.", "Parameters");
		_daysToExpiry = Param<int>(nameof(DaysToExpiry), 30)
			.SetDisplay(nameof(DaysToExpiry), "Fallback calendar days from the first historical candle to expiry.", "Parameters");
		_expiryTime = Param<DateTime?>(nameof(ExpiryTime), null).SetDisplay(nameof(ExpiryTime), "Explicit UTC option expiry", "Parameters");
		_optionType = Param<OptionTypes>(nameof(OptionType), OptionTypes.Call)
			.SetDisplay(nameof(OptionType), "European call or put payoff.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame())
			.SetDisplay(nameof(CandleType), "Finished underlying candle interval.", "Parameters");
		RiskFreeRate = 0.05m;

	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_expiry = null;
		_lastTime = default;
		LastOptionPrice = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		ValidateParameters();
		_expiry = ExpiryTime;
		base.OnStarted2(time);
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(candle => EvaluatePrice(candle)).Start();
		var area = CreateChartArea();
		if (area is not null) DrawCandles(area, subscription);
	}

	private void ValidateParameters()
	{
		if (ExpiryTime is DateTime expiry && expiry.Kind != DateTimeKind.Utc)
			throw new InvalidOperationException("ExpiryTime must be expressed in UTC.");
		if (StrikePrice <= 0m || Volatility < 0m || DaysToExpiry < 0 || !Enum.IsDefined(OptionType)
			|| CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("Strike and candle interval must be positive; volatility and tenor nonnegative; call or put required.");
	}

	/// <summary>Prices one finished underlying candle without placing orders. Repeated or older candles are ignored.</summary>
	/// <param name="candle">Underlying price observation.</param>
	/// <returns>The theoretical option price, or null for an ignored observation.</returns>
	public decimal? EvaluatePrice(ICandleMessage candle)
	{
		ArgumentNullException.ThrowIfNull(candle);
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return null;
		ValidateParameters();
		_expiry ??= ExpiryTime ?? candle.OpenTime.AddDays(DaysToExpiry);
		var remaining = _expiry.Value - candle.OpenTime.Add((TimeSpan)CandleType.Arg);
		var value = CalculatePrice(candle.ClosePrice, remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
		_lastTime = candle.OpenTime;
		LastOptionPrice = value;
		return value;
	}

	/// <summary>Calculates a European value on ACT/365 with zero dividends, including deterministic and expiry cases.</summary>
	/// <param name="spot">Positive underlying price.</param>
	/// <param name="remaining">Nonnegative time to expiry.</param>
	/// <returns>The theoretical call or put price.</returns>
	public decimal CalculatePrice(decimal spot, TimeSpan remaining)
	{
		ValidateParameters();
		if (spot <= 0m || remaining < TimeSpan.Zero)
			throw new ArgumentOutOfRangeException(nameof(spot), "Spot must be positive and remaining tenor nonnegative.");
		var years = remaining.TotalDays / 365.0;
		var d1 = DerivativesHelper.D1(spot, StrikePrice, RiskFreeRate, 0m, Volatility, years);
		return DerivativesHelper.Premium(OptionType, StrikePrice, spot, RiskFreeRate, 0m, Volatility, years, d1);
	}
}
