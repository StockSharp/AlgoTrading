namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Crypto MVRV ZScore Strategy with finalized data and explicit inputs.</summary>
public class CryptoMvrvZScoreStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _zScoreCalculationPeriod;
	private readonly StrategyParam<decimal> _longEntryThreshold;
	private readonly StrategyParam<decimal> _shortEntryThreshold;
	private readonly StrategyParam<Sides?> _tradeDirection;
	private readonly StrategyParam<Security> _realizedValueSecurity;
	private DateTime _lastTime;
	private Order _pending;
	private readonly Dictionary<SecurityId, ICandleMessage> _latest = new();
	private readonly Queue<decimal> _spreads = new();
	private decimal? _previousZ;

	/// <summary>Initializes the strategy parameters.</summary>
	public CryptoMvrvZScoreStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_zScoreCalculationPeriod = Param<int>(nameof(ZScoreCalculationPeriod), 252).SetDisplay(nameof(ZScoreCalculationPeriod), "ZScoreCalculationPeriod calculation length.", "Parameters");
		_longEntryThreshold = Param<decimal>(nameof(LongEntryThreshold), 0.382m).SetDisplay(nameof(LongEntryThreshold), "LongEntryThreshold threshold.", "Parameters");
		_shortEntryThreshold = Param<decimal>(nameof(ShortEntryThreshold), -0.382m).SetDisplay(nameof(ShortEntryThreshold), "ShortEntryThreshold threshold.", "Parameters");
		_tradeDirection = Param<Sides?>(nameof(TradeDirection), null).SetDisplay(nameof(TradeDirection), "Allowed entry direction; null allows both and opposite signals always close.", "Parameters");
		_realizedValueSecurity = Param<Security>(nameof(RealizedValueSecurity), null).SetDisplay(nameof(RealizedValueSecurity), "Required external published input; no price proxy is selected automatically.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>ZScoreCalculationPeriod calculation length.</summary>
	public int ZScoreCalculationPeriod
	{
		get => _zScoreCalculationPeriod.Value;
		set => _zScoreCalculationPeriod.Value = value;
	}

	/// <summary>LongEntryThreshold threshold.</summary>
	public decimal LongEntryThreshold
	{
		get => _longEntryThreshold.Value;
		set => _longEntryThreshold.Value = value;
	}

	/// <summary>ShortEntryThreshold threshold.</summary>
	public decimal ShortEntryThreshold
	{
		get => _shortEntryThreshold.Value;
		set => _shortEntryThreshold.Value = value;
	}

	/// <summary>Allowed entry direction; null allows both and opposite signals always close.</summary>
	public Sides? TradeDirection
	{
		get => _tradeDirection.Value;
		set => _tradeDirection.Value = value;
	}

	/// <summary>Required external published input; no price proxy is selected automatically.</summary>
	public Security RealizedValueSecurity
	{
		get => _realizedValueSecurity.Value;
		set => _realizedValueSecurity.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		RequireInput(); return [(Security, CandleType), (RealizedValueSecurity, CandleType)];
	}

	private void RequireInput()
	{
		if (RealizedValueSecurity is null || Security is null || string.IsNullOrWhiteSpace(RealizedValueSecurity.Id) || string.Equals(RealizedValueSecurity.Id, Security.Id, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("A distinct external published input security is required.");
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_latest.Clear();
		_spreads.Clear(); _previousZ = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || ZScoreCalculationPeriod < 2 || ShortEntryThreshold >= LongEntryThreshold || TradeDirection is not (null or Sides.Buy or Sides.Sell))
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		RequireInput();
		SubscribeCandles(CandleType, true, RealizedValueSecurity).Bind(ProcessCandle).Start();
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
		if (!_latest.TryGetValue(Security.Id.ToSecurityId(), out var primary) || !_latest.TryGetValue(RealizedValueSecurity.Id.ToSecurityId(), out var external)
			|| primary.OpenTime != external.OpenTime || primary.OpenTime <= _lastTime) return;
		_lastTime = primary.OpenTime;
		_spreads.Enqueue(primary.ClosePrice - external.ClosePrice); while (_spreads.Count > ZScoreCalculationPeriod) _spreads.Dequeue();
		if (_spreads.Count < ZScoreCalculationPeriod) return;
		var average = _spreads.Average(); var variance = _spreads.Average(v => (v - average) * (v - average));
		if (variance <= 0m) { _previousZ = null; return; }
		var z = (_spreads.Last() - average) / (decimal)Math.Sqrt((double)variance);
		var up = _previousZ <= LongEntryThreshold && z > LongEntryThreshold; var down = _previousZ >= ShortEntryThreshold && z < ShortEntryThreshold; _previousZ = z;
		if (!CanTrade()) return;
		if (up) MoveTo(TradeDirection != Sides.Sell ? Volume : Math.Max(Position, 0m));
		else if (down) MoveTo(TradeDirection != Sides.Buy ? -Volume : Math.Min(Position, 0m));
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

}
