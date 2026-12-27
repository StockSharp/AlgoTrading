namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Derivatives;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Charting;
using StockSharp.Messages;

/// <summary>Interval delta hedge of a declared option position using the underlying asset.</summary>
public class BlackScholesDeltaHedgeStrategy : Strategy
{
	private readonly StrategyParam<decimal> _strikePrice;
	private readonly StrategyParam<decimal> _volatility;
	private readonly StrategyParam<int> _daysToExpiry;
	private readonly StrategyParam<DateTime?> _expiryTime;
	private readonly StrategyParam<OptionTypes> _optionType;
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<Sides> _positionSide;
	private readonly StrategyParam<decimal> _positionSize;
	private readonly StrategyParam<TimeSpan> _hedgeInterval;
	private DateTime _nextHedge;
	private IChartLineElement _deltaLine;
	private Order _pending;
	private DateTime? _expiry;
	private DateTime _lastTime;

	/// <summary>Latest theoretical value of the option being hedged.</summary>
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

	/// <summary>Side of the externally held option position.</summary>
	public Sides PositionSide
	{
		get => _positionSide.Value;
		set => _positionSide.Value = value;
	}

	/// <summary>Positive number of option units to hedge.</summary>
	public decimal PositionSize
	{
		get => _positionSize.Value;
		set => _positionSize.Value = value;
	}

	/// <summary>Minimum interval between underlying rebalances.</summary>
	public TimeSpan HedgeInterval
	{
		get => _hedgeInterval.Value;
		set => _hedgeInterval.Value = value;
	}

	/// <summary>Initializes the documented option and hedge parameters.</summary>
	public BlackScholesDeltaHedgeStrategy()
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
		_positionSide = Param<Sides>(nameof(PositionSide), Sides.Buy)
			.SetDisplay(nameof(PositionSide), "Side of the externally held option position.", "Parameters");
		_positionSize = Param<decimal>(nameof(PositionSize), 1m)
			.SetDisplay(nameof(PositionSize), "Positive number of option units to hedge.", "Parameters");
		_hedgeInterval = Param<TimeSpan>(nameof(HedgeInterval), TimeSpan.FromHours(1))
			.SetDisplay(nameof(HedgeInterval), "Minimum interval between underlying rebalances.", "Parameters");
		OrderRegistering += order => _pending = order;
		RiskFreeRate = 0.05m;

	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_deltaLine = null;
		_expiry = null;
		_nextHedge = default;
		_pending = null;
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
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			_deltaLine = area.Chart.CreateLineElement();
			_deltaLine.FullTitle = "Delta";
			area.Chart.AddElement(CreateChartArea(), _deltaLine);
		}
	}

	private void ValidateParameters()
	{
		if (ExpiryTime is DateTime expiry && expiry.Kind != DateTimeKind.Utc)
			throw new InvalidOperationException("ExpiryTime must be expressed in UTC.");
		if (PositionSize <= 0m || HedgeInterval <= TimeSpan.Zero || !Enum.IsDefined(PositionSide) || StrikePrice <= 0m || Volatility < 0m || DaysToExpiry < 0 || !Enum.IsDefined(OptionType)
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

	/// <summary>Calculates the option's signed underlying sensitivity on ACT/365.</summary>
	/// <param name="spot">Positive underlying price.</param>
	/// <param name="remaining">Nonnegative time to expiry.</param>
	/// <returns>Call delta or put delta, independently of the option position side.</returns>
	public decimal CalculateDelta(decimal spot, TimeSpan remaining)
	{
		ValidateParameters();
		if (spot <= 0m || remaining < TimeSpan.Zero)
			throw new ArgumentOutOfRangeException(nameof(spot), "Spot must be positive and remaining tenor nonnegative.");
		var years = remaining.TotalDays / 365.0;
		if (Volatility == 0m || remaining == TimeSpan.Zero)
		{
			var boundary = StrikePrice * (decimal)Math.Exp(-(double)RiskFreeRate * years);
			var callDelta = spot > boundary ? 1m : spot < boundary ? 0m : 0.5m;
			return callDelta - (OptionType == OptionTypes.Put ? 1m : 0m);
		}
		var d1 = DerivativesHelper.D1(spot, StrikePrice, RiskFreeRate, 0m, Volatility, years);
		return DerivativesHelper.Delta(OptionType, spot, d1);
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (EvaluatePrice(candle) is null || !IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		var now = candle.OpenTime.Add((TimeSpan)CandleType.Arg);
		if (now >= _expiry.Value)
		{
			MoveTo(0m);
			return;
		}
		if (now < _nextHedge) return;
		var delta = CalculateDelta(candle.ClosePrice, _expiry.Value - now);
		if (_deltaLine is not null)
		{
			var chart = GetChart();
			var data = chart.CreateData();
			data.Group(candle.OpenTime).Add(_deltaLine, (double)delta, double.NaN);
			chart.Draw(data);
		}
		var target = -delta * PositionSize * (PositionSide == Sides.Buy ? 1m : -1m);
		var step = Security.VolumeStep ?? 1m;
		if (step <= 0m) throw new InvalidOperationException("A positive underlying volume step is required.");
		MoveTo(decimal.Truncate(target / step) * step);
		_nextHedge = now.Add(HedgeInterval);
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m) BuyMarket(change);
		else if (change < 0m) SellMarket(-change);
	}
}
