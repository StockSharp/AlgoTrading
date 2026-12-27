namespace StockSharp.Samples.Strategies;

using System;

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;
/// <summary>Overnight Sentiment Anomaly strategy.</summary>
public class OvernightSentimentAnomalyStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pEntryThreshold;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string> _pSignalHistoryFile;
	private readonly StrategyParam<TimeSpan> _pMaxAge;
	private readonly StrategyParam<TimeSpan> _pSessionOpen;
	private readonly StrategyParam<TimeSpan> _pSessionClose;
	private readonly List<(DateTime published, decimal[] values)> _observations = [];
	private int _observationIndex;
	private DateTime? _holdingDate;
	private DateTime _lastEntryDate;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public OvernightSentimentAnomalyStrategy()
	{
		_pEntryThreshold = Param(nameof(EntryThreshold), 0.4m).SetRange(0.2m, 5m).SetDisplay("Entry Threshold", "Z-score threshold required to open a position", "Signals");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromHours(4).TimeFrame()).SetDisplay("Candle Type", "Time frame for candles", "General");
		_pSignalHistoryFile = Param<string>(nameof(SignalHistoryFile), (string)null).SetDisplay("Signal History File", "Required file containing timestamped published inputs", "Strategy");
		_pMaxAge = Param(nameof(MaxAge), TimeSpan.FromDays(1)).SetDisplay("Max Age", "Maximum age of a published input", "Strategy");
		_pSessionOpen = Param(nameof(SessionOpen), TimeSpan.FromHours(9)).SetDisplay("Session Open", "Session Open", "Strategy");
		_pSessionClose = Param(nameof(SessionClose), TimeSpan.FromHours(16)).SetDisplay("Session Close", "Session Close", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Entry Threshold.</summary>
	public decimal EntryThreshold { get => _pEntryThreshold.Value; set => _pEntryThreshold.Value = value; }
	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Signal History File.</summary>
	public string SignalHistoryFile { get => _pSignalHistoryFile.Value; set => _pSignalHistoryFile.Value = value; }
	/// <summary>Max Age.</summary>
	public TimeSpan MaxAge { get => _pMaxAge.Value; set => _pMaxAge.Value = value; }
	/// <summary>Session Open.</summary>
	public TimeSpan SessionOpen { get => _pSessionOpen.Value; set => _pSessionOpen.Value = value; }
	/// <summary>Session Close.</summary>
	public TimeSpan SessionClose { get => _pSessionClose.Value; set => _pSessionClose.Value = value; }

	/// <inheritdoc/>
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => Security is null ? [] : [(Security, CandleType)];
	/// <inheritdoc/>
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_observations.Clear();
		_observationIndex = -1;
		_holdingDate = null;
		_lastEntryDate = default;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		LoadObservations();
		if (SessionOpen < TimeSpan.Zero || SessionClose <= SessionOpen || SessionClose >= TimeSpan.FromDays(1))
			throw new InvalidOperationException("UTC session times must be ordered within one day.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
	}

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading() && (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

	private void ApplyTarget(decimal target)
	{
		var delta = target - Position;
		if (delta > 0m)
			_pendingOrder = BuyMarket(delta);
		else if (delta < 0m)
			_pendingOrder = SellMarket(-delta);
	}

	private static decimal CandleValue(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(candle);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private static decimal NumberValue(IIndicator indicator, decimal number, DateTime time)
	{
		var value = indicator.Process(number, time, true);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var time = candle.CloseTime.AddTicks(1);
		if (time.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || !CanTrade)
			return;
		if (Position > 0m && _holdingDate is DateTime held && time.Date > held && time.TimeOfDay >= SessionOpen)
		{
			ApplyTarget(0m);
			_holdingDate = null;
			return;
		}

		if (Position != 0m || time.TimeOfDay < SessionClose || time.TimeOfDay >= SessionClose + (TimeSpan)CandleType.Arg || _lastEntryDate == time.Date)
			return;
		_lastEntryDate = time.Date;
		var row = ReadObservation(candle.CloseTime);
		if (row is null || row[0] <= EntryThreshold)
			return;
		_holdingDate = time.Date;
		ApplyTarget(Volume);
	}

	private void LoadObservations()
	{
		if (string.IsNullOrWhiteSpace(SignalHistoryFile) || !File.Exists(SignalHistoryFile) || MaxAge <= TimeSpan.Zero)
			throw new InvalidOperationException("SignalHistoryFile and a positive MaxAge are required.");
		var lines = File.ReadAllLines(SignalHistoryFile);
		if (lines.Length < 2 || lines[0].Trim() != "PublishedAt,SecurityId,Sentiment")
			throw new InvalidOperationException("SignalHistoryFile has an invalid header or contains no observations.");
		var keys = new HashSet<(DateTime, string)>();
		foreach (var line in lines.Skip(1))
		{
			var cells = line.Split(',').Select(x => x.Trim()).ToArray();
			if (cells.Length != 3 || !DateTime.TryParseExact(cells[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var published) || published.Kind != DateTimeKind.Utc || string.IsNullOrWhiteSpace(cells[1]) || !keys.Add((published, cells[1].ToUpperInvariant())))
				throw new InvalidOperationException("SignalHistoryFile contains an invalid UTC publication or duplicate observation.");
			var values = new decimal[1];
			for (var i = 0; i < values.Length; i++)
				if (!decimal.TryParse(cells[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
					throw new InvalidOperationException("SignalHistoryFile contains a nonnumeric factor.");
			if (values[0] < -1m || values[0] > 1m)
				throw new InvalidOperationException("SignalHistoryFile contains an out-of-range factor.");
			if (string.Equals(cells[1], Security.Id, StringComparison.OrdinalIgnoreCase))
				_observations.Add((published, values));
		}

		_observations.Sort((a, b) => a.published.CompareTo(b.published));
	}

	private decimal[] ReadObservation(DateTime time)
	{
		while (_observationIndex + 1 < _observations.Count && _observations[_observationIndex + 1].published <= time)
			_observationIndex++;
		if (_observationIndex < 0)
			return null;
		var row = _observations[_observationIndex];
		return time - row.published <= MaxAge ? row.values : null;
	}
}
