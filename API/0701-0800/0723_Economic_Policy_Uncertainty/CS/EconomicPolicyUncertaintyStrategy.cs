namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Economic Policy Uncertainty trading rules.</summary>
public class EconomicPolicyUncertaintyStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _smaLength;
	private readonly StrategyParam<decimal> _threshold;
	private readonly StrategyParam<int> _exitPeriods;
	private readonly StrategyParam<Security> _policySecurity;
	private DateTime _lastTime;
	private Order _pending;
	private readonly Dictionary<SecurityId, ICandleMessage> _latest = new();
	private decimal? _previousMean;
	private int _held;
	private decimal _clockPosition;

	/// <summary>Initializes the strategy parameters.</summary>
	public EconomicPolicyUncertaintyStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_smaLength = Param<int>(nameof(SmaLength), 2).SetDisplay(nameof(SmaLength), "SmaLength calculation length.", "Parameters");
		_threshold = Param<decimal>(nameof(Threshold), 187m).SetDisplay(nameof(Threshold), "Threshold threshold.", "Parameters");
		_exitPeriods = Param<int>(nameof(ExitPeriods), 10).SetDisplay(nameof(ExitPeriods), "ExitPeriods calculation length.", "Parameters");
		_policySecurity = Param<Security>(nameof(PolicySecurity), null).SetDisplay(nameof(PolicySecurity), "Required external published input; no price proxy is selected automatically.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, _) => { if (Position == 0m || _clockPosition == 0m) _held = 0; _clockPosition = Position; };
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>SmaLength calculation length.</summary>
	public int SmaLength
	{
		get => _smaLength.Value;
		set => _smaLength.Value = value;
	}

	/// <summary>Threshold threshold.</summary>
	public decimal Threshold
	{
		get => _threshold.Value;
		set => _threshold.Value = value;
	}

	/// <summary>ExitPeriods calculation length.</summary>
	public int ExitPeriods
	{
		get => _exitPeriods.Value;
		set => _exitPeriods.Value = value;
	}

	/// <summary>Required external published input; no price proxy is selected automatically.</summary>
	public Security PolicySecurity
	{
		get => _policySecurity.Value;
		set => _policySecurity.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		RequireInput(); return [(Security, CandleType), (PolicySecurity, CandleType)];
	}

	private void RequireInput()
	{
		if (PolicySecurity is null || Security is null || string.IsNullOrWhiteSpace(PolicySecurity.Id) || string.Equals(PolicySecurity.Id, Security.Id, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("A distinct external published input security is required.");
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_latest.Clear();
		_previousMean = null; _held = 0; _clockPosition = 0m;
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || SmaLength < 1 || Threshold <= 0m || ExitPeriods < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		RequireInput();
		SubscribeCandles(CandleType, true, PolicySecurity).Bind(ProcessCandle).Start();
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
		if (!_latest.TryGetValue(Security.Id.ToSecurityId(), out var primary) || !_latest.TryGetValue(PolicySecurity.Id.ToSecurityId(), out var external)
			|| primary.OpenTime != external.OpenTime || primary.OpenTime <= _lastTime) return;
		_lastTime = primary.OpenTime;
		var average = Mean("policy", SmaLength, external.ClosePrice); if (average is null) return;
		var before = _previousMean; _previousMean = average; if (Position > 0m) _held++;
		if (!CanTrade()) return;
		if (Position > 0m && _held >= ExitPeriods) MoveTo(0m);
		else if (Position == 0m && before <= Threshold && average > Threshold) MoveTo(Volume);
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

	private decimal? Mean(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Average();
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

}
