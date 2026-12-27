namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;
using Ecng.Common;
using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Trades only when the population spread Z-scores of three complete UTC timeframes agree.</summary>
public class BitcoinFuturesSpotTriFrameStrategy : Strategy
{
	private readonly StrategyParam<Security> _spotSecurity;
	private readonly StrategyParam<int> _length;
	private readonly StrategyParam<decimal> _zThreshold;
	private readonly StrategyParam<TimeSpan> _secondTimeFrame;
	private readonly StrategyParam<TimeSpan> _thirdTimeFrame;
	private readonly StrategyParam<int> _holdDays;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private readonly StrategyParam<DataType> _candleType;
	private readonly Dictionary<DateTime, decimal> _futureCloses = new();
	private readonly Dictionary<DateTime, decimal> _spotCloses = new();
	private readonly Queue<decimal>[] _windows = [new(), new(), new()];
	private readonly decimal?[] _scores = new decimal?[3];
	private readonly long[] _buckets = [-1, -1, -1];
	private readonly int[] _counts = new int[3];
	private DateTime _lastPair, _entryTime, _lastHoldingExit;
	private decimal _filledPosition;
	private Order _pending;

	/// <summary>Distinct BTC spot leg quoted in the same currency as the futures price.</summary>
	public Security SpotSecurity
	{
		get => _spotSecurity.Value;
		set => _spotSecurity.Value = value;
	}

	/// <summary>Population spread window for each independently completed timeframe.</summary>
	public int Length
	{
		get => _length.Value;
		set => _length.Value = value;
	}

	/// <summary>Strict common absolute spread Z-score threshold.</summary>
	public decimal ZThreshold
	{
		get => _zThreshold.Value;
		set => _zThreshold.Value = value;
	}

	/// <summary>Second complete UTC timeframe, an integral source-frame multiple.</summary>
	public TimeSpan SecondTimeFrame
	{
		get => _secondTimeFrame.Value;
		set => _secondTimeFrame.Value = value;
	}

	/// <summary>Third complete UTC timeframe, longer than the second.</summary>
	public TimeSpan ThirdTimeFrame
	{
		get => _thirdTimeFrame.Value;
		set => _thirdTimeFrame.Value = value;
	}

	/// <summary>Maximum calendar days from the first actual entry fill.</summary>
	public int HoldDays
	{
		get => _holdDays.Value;
		set => _holdDays.Value = value;
	}

	/// <summary>Optional native entry-price percentage take profit; zero disables it.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
	}

	/// <summary>Optional native entry-price percentage stop loss; zero disables it.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <summary>Identical finished time-frame candles for both price legs.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Initializes the strategy parameters.</summary>
	public BitcoinFuturesSpotTriFrameStrategy()
	{
		_spotSecurity = Param<Security>(nameof(SpotSecurity), null).SetDisplay(nameof(SpotSecurity), "Distinct BTC spot leg quoted in the same currency as the futures price.", "Parameters");
		_length = Param<int>(nameof(Length), 20).SetDisplay(nameof(Length), "Population spread window for each independently completed timeframe.", "Parameters");
		_zThreshold = Param<decimal>(nameof(ZThreshold), 1m).SetDisplay(nameof(ZThreshold), "Strict common absolute spread Z-score threshold.", "Parameters");
		_secondTimeFrame = Param<TimeSpan>(nameof(SecondTimeFrame), TimeSpan.FromMinutes(5)).SetDisplay(nameof(SecondTimeFrame), "Second complete UTC timeframe, an integral source-frame multiple.", "Parameters");
		_thirdTimeFrame = Param<TimeSpan>(nameof(ThirdTimeFrame), TimeSpan.FromMinutes(15)).SetDisplay(nameof(ThirdTimeFrame), "Third complete UTC timeframe, longer than the second.", "Parameters");
		_holdDays = Param<int>(nameof(HoldDays), 5).SetDisplay(nameof(HoldDays), "Maximum calendar days from the first actual entry fill.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 0m).SetDisplay(nameof(TakeProfitPercent), "Optional native entry-price percentage take profit; zero disables it.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 0m).SetDisplay(nameof(StopLossPercent), "Optional native entry-price percentage stop loss; zero disables it.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Identical finished time-frame candles for both price legs.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			if (Position != 0m && Math.Sign(Position) != Math.Sign(_filledPosition))
				_entryTime = trade.Trade.ServerTime;
			if (Position == 0m) _entryTime = default;
			_filledPosition = Position;
		};
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		if (Security is null || SpotSecurity is null || string.Equals(Security.Id, SpotSecurity.Id, StringComparison.OrdinalIgnoreCase))
			throw new InvalidOperationException("Distinct futures Security and SpotSecurity are required; one price cannot represent both legs.");
		return [(Security, CandleType), (SpotSecurity, CandleType)];
	}


	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_futureCloses.Clear(); _spotCloses.Clear();
		for (var i = 0; i < 3; i++) { _windows[i].Clear(); _scores[i] = null; _buckets[i] = -1; _counts[i] = 0; }
		_lastPair = _entryTime = _lastHoldingExit = default; _filledPosition = 0m; _pending = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		GetWorkingSecurities().ToArray();
		if (Length < 2 || ZThreshold <= 0m || HoldDays <= 0 || TakeProfitPercent < 0m || StopLossPercent < 0m
			|| CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero
			|| SecondTimeFrame <= frame || ThirdTimeFrame <= SecondTimeFrame
			|| SecondTimeFrame.Ticks % frame.Ticks != 0 || ThirdTimeFrame.Ticks % frame.Ticks != 0)
			throw new InvalidOperationException("Three ordered, integral timeframes, a formed spread window, positive threshold and holding limit are required.");
		base.OnStarted2(time);
		StartProtection(TakeProfitPercent > 0m ? TakeProfitPercent.Percents() : new Unit(),
			StopLossPercent > 0m ? StopLossPercent.Percents() : new Unit(), useMarketOrders: true);
		var futures = SubscribeCandles(CandleType, true, Security);
		futures.Bind(candle => ProcessLeg(candle, _futureCloses)).Start();
		SubscribeCandles(CandleType, true, SpotSecurity).Bind(candle => ProcessLeg(candle, _spotCloses)).Start();
		var area = CreateChartArea();
		if (area is not null) { DrawCandles(area, futures); DrawOwnTrades(area); }
	}

	private void ProcessLeg(ICandleMessage candle, Dictionary<DateTime, decimal> closes)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastPair) return;
		if (candle.ClosePrice <= 0m) throw new InvalidOperationException("Both leg closes must be positive.");
		// Calendar risk must remain actionable when the observed spot feed stops.
		if (ReferenceEquals(closes, _futureCloses) && Position != 0m
			&& candle.OpenTime.Add((TimeSpan)CandleType.Arg) >= _entryTime.AddDays(HoldDays)
			&& IsFormedAndOnlineAndAllowTrading()
			&& (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed))
		{
			_lastHoldingExit = candle.OpenTime;
			MoveTo(0m);
		}
		closes[candle.OpenTime] = candle.ClosePrice;
		if (_futureCloses.TryGetValue(candle.OpenTime, out var future) && _spotCloses.TryGetValue(candle.OpenTime, out var spot))
		{
			_lastPair = candle.OpenTime;
			foreach (var key in _futureCloses.Keys.Where(key => key <= _lastPair).ToArray()) _futureCloses.Remove(key);
			foreach (var key in _spotCloses.Keys.Where(key => key <= _lastPair).ToArray()) _spotCloses.Remove(key);
			ProcessPair(candle.OpenTime, future, spot);
		}
		if (closes.Count > 1024) closes.Remove(closes.Keys.Min());
	}

	private void ProcessPair(DateTime openTime, decimal future, decimal spot)
	{
		var frame = (TimeSpan)CandleType.Arg;
		var closeTime = openTime.Add(frame);
		long[] ticks = [frame.Ticks, SecondTimeFrame.Ticks, ThirdTimeFrame.Ticks];
		var spread = future - spot;
		for (var i = 0; i < 3; i++)
		{
			var bucket = openTime.Ticks / ticks[i];
			if (_buckets[i] != bucket) { _buckets[i] = bucket; _counts[i] = 0; }
			_counts[i]++;
			if (_counts[i] != ticks[i] / frame.Ticks || closeTime.Ticks % ticks[i] != 0) continue;
			var values = _windows[i];
			values.Enqueue(spread);
			while (values.Count > Length) values.Dequeue();
			_scores[i] = null;
			if (values.Count != Length) continue;
			var mean = values.Average();
			var deviation = (decimal)Math.Sqrt((double)values.Average(value => (value - mean) * (value - mean)));
			if (deviation > 0m) _scores[i] = (spread - mean) / deviation;
		}
		if (openTime == _lastHoldingExit || !IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		if (Position != 0m && closeTime >= _entryTime.AddDays(HoldDays)) { MoveTo(0m); return; }
		if (_scores.All(value => value is decimal score && score > ZThreshold)) MoveTo(Volume);
		else if (_scores.All(value => value is decimal score && score < -ZThreshold)) MoveTo(-Volume);
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m) BuyMarket(change);
		else if (change < 0m) SellMarket(-change);
	}
}
