namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Ecng.Common;
using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Trades population Z-score crossings of timestamped published Bitcoin long/short ratios.</summary>
public class BitcoinLeverageSentimentStrategy : Strategy
{
	private readonly StrategyParam<string> _ratioHistoryFile;
	private readonly StrategyParam<int> _zLength;
	private readonly StrategyParam<decimal> _longEntry;
	private readonly StrategyParam<decimal> _longExit;
	private readonly StrategyParam<decimal> _shortEntry;
	private readonly StrategyParam<decimal> _shortExit;
	private readonly StrategyParam<Sides?> _tradeDirection;
	private readonly StrategyParam<DataType> _candleType;
	private readonly Queue<decimal> _ratios = new();
	private (DateTime time, decimal ratio)[] _observations = [];
	private int _cursor;
	private DateTime _lastTime;
	private decimal? _lastZ;
	private Order _pending;

	/// <summary>UTF-8 CSV of publication Time and positive LongShortRatio.</summary>
	public string RatioHistoryFile
	{
		get => _ratioHistoryFile.Value;
		set => _ratioHistoryFile.Value = value;
	}

	/// <summary>Number of published ratio observations in the population Z-score.</summary>
	public int ZLength
	{
		get => _zLength.Value;
		set => _zLength.Value = value;
	}

	/// <summary>Strict upward long-entry Z-score crossing.</summary>
	public decimal LongEntry
	{
		get => _longEntry.Value;
		set => _longEntry.Value = value;
	}

	/// <summary>Strict downward long-exit Z-score crossing.</summary>
	public decimal LongExit
	{
		get => _longExit.Value;
		set => _longExit.Value = value;
	}

	/// <summary>Strict downward short-entry Z-score crossing.</summary>
	public decimal ShortEntry
	{
		get => _shortEntry.Value;
		set => _shortEntry.Value = value;
	}

	/// <summary>Strict upward short-exit Z-score crossing.</summary>
	public decimal ShortExit
	{
		get => _shortExit.Value;
		set => _shortExit.Value = value;
	}

	/// <summary>Allowed entry side, or both when null.</summary>
	public Sides? TradeDirection
	{
		get => _tradeDirection.Value;
		set => _tradeDirection.Value = value;
	}

	/// <summary>Finished price candles used to consume already published ratios.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Initializes the strategy parameters.</summary>
	public BitcoinLeverageSentimentStrategy()
	{
		_ratioHistoryFile = Param<string>(nameof(RatioHistoryFile), string.Empty).SetDisplay(nameof(RatioHistoryFile), "UTF-8 CSV of publication Time and positive LongShortRatio.", "Parameters");
		_zLength = Param<int>(nameof(ZLength), 252).SetDisplay(nameof(ZLength), "Number of published ratio observations in the population Z-score.", "Parameters");
		_longEntry = Param<decimal>(nameof(LongEntry), 1m).SetDisplay(nameof(LongEntry), "Strict upward long-entry Z-score crossing.", "Parameters");
		_longExit = Param<decimal>(nameof(LongExit), -1.618m).SetDisplay(nameof(LongExit), "Strict downward long-exit Z-score crossing.", "Parameters");
		_shortEntry = Param<decimal>(nameof(ShortEntry), -1.618m).SetDisplay(nameof(ShortEntry), "Strict downward short-entry Z-score crossing.", "Parameters");
		_shortExit = Param<decimal>(nameof(ShortExit), 1m).SetDisplay(nameof(ShortExit), "Strict upward short-exit Z-score crossing.", "Parameters");
		_tradeDirection = Param<Sides?>(nameof(TradeDirection), null).SetDisplay(nameof(TradeDirection), "Allowed entry side, or both when null.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished price candles used to consume already published ratios.", "Parameters");
		OrderRegistering += order => _pending = order;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		if (string.IsNullOrWhiteSpace(RatioHistoryFile) || !File.Exists(RatioHistoryFile))
			throw new InvalidOperationException("RatioHistoryFile must name a published long/short ratio CSV; price candles cannot replace sentiment data.");
		return [(Security, CandleType)];
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_ratios.Clear();
		_observations = [];
		_cursor = 0;
		_lastTime = default;
		_lastZ = null;
		_pending = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (ZLength < 2 || LongExit >= LongEntry || ShortEntry >= ShortExit
			|| TradeDirection is Sides direction && !Enum.IsDefined(direction)
			|| CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("At least two observations, ordered thresholds and a positive candle interval are required.");
		GetWorkingSecurities().ToArray();
		var records = new List<(DateTime time, decimal ratio)>();
		var lines = File.ReadLines(RatioHistoryFile).Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
		if (lines.Length < 2 || lines[0].Trim() != "Time,LongShortRatio")
			throw new InvalidOperationException("Expected Time,LongShortRatio and at least one published observation.");
		foreach (var line in lines.Skip(1))
		{
			var fields = line.Split(',');
			if (fields.Length != 2
				|| !DateTime.TryParse(fields[0], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var published)
				|| !decimal.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var ratio)
				|| ratio <= 0m || records.Count > 0 && published <= records[^1].time)
				throw new InvalidOperationException("Ratios must be positive and publication times strictly increasing UTC timestamps.");
			records.Add((published, ratio));
		}
		_observations = records.ToArray();
		base.OnStarted2(time);
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return;
		_lastTime = candle.OpenTime;
		var availableAt = candle.OpenTime.Add((TimeSpan)CandleType.Arg);
		var previous = _lastZ;
		var changed = false;
		while (_cursor < _observations.Length && _observations[_cursor].time <= availableAt)
		{
			_ratios.Enqueue(_observations[_cursor++].ratio);
			while (_ratios.Count > ZLength) _ratios.Dequeue();
			_lastZ = null;
			if (_ratios.Count == ZLength)
			{
				var mean = _ratios.Average();
				var deviation = (decimal)Math.Sqrt((double)_ratios.Average(value => (value - mean) * (value - mean)));
				if (deviation > 0m) _lastZ = (_ratios.Last() - mean) / deviation;
			}
			changed = true;
		}
		if (!changed || previous is not decimal before || _lastZ is not decimal z
			|| !IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		decimal? target = null;
		if (before <= LongEntry && z > LongEntry)
			target = TradeDirection is null or Sides.Buy ? Volume : 0m;
		else if (before >= ShortEntry && z < ShortEntry)
			target = TradeDirection is null or Sides.Sell ? -Volume : 0m;
		else if (Position > 0m && before >= LongExit && z < LongExit || Position < 0m && before <= ShortExit && z > ShortExit)
			target = 0m;
		if (target is decimal value)
		{
			var change = value - Position;
			if (change > 0m) BuyMarket(change);
			else if (change < 0m) SellMarket(-change);
		}
	}
}
