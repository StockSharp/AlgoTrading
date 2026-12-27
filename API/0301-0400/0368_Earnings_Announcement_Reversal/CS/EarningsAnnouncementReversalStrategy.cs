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
/// <summary>Earnings Announcement Reversal strategy.</summary>
public class EarningsAnnouncementReversalStrategy : Strategy
{
	private readonly StrategyParam<int> _pLookbackDays;
	private readonly StrategyParam<int> _pHoldingDays;
	private readonly StrategyParam<decimal> _pReversalThreshold;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string> _pEarningsCalendarFile;
	private readonly List<(DateTime published, DateTime date, bool buyback)> _events = [];
	private readonly HashSet<DateTime> _seen = [];
	private readonly SortedDictionary<DateTime, decimal> _dailyCloses = [];
	private DateTime? _due;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public EarningsAnnouncementReversalStrategy()
	{
		_pLookbackDays = Param(nameof(LookbackDays), 5).SetRange(2, 30).SetDisplay("Lookback Days", "Number of bars used to calculate recent return", "Parameters");
		_pHoldingDays = Param(nameof(HoldingDays), 3).SetRange(1, 20).SetDisplay("Holding Days", "Bars to hold the position after the event", "Parameters");
		_pReversalThreshold = Param(nameof(ReversalThreshold), 1.2m).SetRange(0.1m, 20m).SetDisplay("Reversal Threshold", "Absolute momentum threshold used to classify winners and losers", "Parameters");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pEarningsCalendarFile = Param<string>(nameof(EarningsCalendarFile), (string)null).SetDisplay("Earnings Calendar File", "Required file containing timestamped published inputs", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Lookback Days.</summary>
	public int LookbackDays { get => _pLookbackDays.Value; set => _pLookbackDays.Value = value; }
	/// <summary>Holding Days.</summary>
	public int HoldingDays { get => _pHoldingDays.Value; set => _pHoldingDays.Value = value; }
	/// <summary>Reversal Threshold.</summary>
	public decimal ReversalThreshold { get => _pReversalThreshold.Value; set => _pReversalThreshold.Value = value; }
	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Earnings Calendar File.</summary>
	public string EarningsCalendarFile { get => _pEarningsCalendarFile.Value; set => _pEarningsCalendarFile.Value = value; }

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
		_events.Clear();
		_seen.Clear();
		_dailyCloses.Clear();
		_due = null;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (string.IsNullOrWhiteSpace(EarningsCalendarFile) || !File.Exists(EarningsCalendarFile))
			throw new InvalidOperationException("EarningsCalendarFile is required; earnings and buybacks cannot be inferred from OHLC.");
		var lines = File.ReadAllLines(EarningsCalendarFile);
		if (lines.Length < 2 || lines[0].Trim() != "PublishedAt,SecurityId,EventDate,BuybackActive")
			throw new InvalidOperationException("EarningsCalendarFile requires PublishedAt,SecurityId,EventDate,BuybackActive.");
		var keys = new HashSet<(DateTime, string, DateTime)>();
		foreach (var line in lines.Skip(1))
		{
			var row = line.Split(',').Select(cell => cell.Trim()).ToArray();
			if (row.Length != 4 || !DateTime.TryParseExact(row[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var published) || published.Kind != DateTimeKind.Utc || string.IsNullOrWhiteSpace(row[1]) || !DateTime.TryParseExact(row[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date) || row[3] is not ("0" or "1") || !keys.Add((published, row[1].ToUpperInvariant(), date)))
				throw new InvalidOperationException("EarningsCalendarFile contains an invalid or duplicate publication.");
			if (string.Equals(row[1], Security.Id, StringComparison.OrdinalIgnoreCase))
				_events.Add((published, date, row[3] == "1"));
		}

		if (LookbackDays < 1 || HoldingDays < 1 || ReversalThreshold < 0m)
			throw new InvalidOperationException("Positive completed history and nonnegative calendar windows are required.");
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
		var date = candle.OpenTime.Date;
		if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
			return;
		_dailyCloses[date] = candle.ClosePrice;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (_due is DateTime due && date >= due)
			{
				ApplyTarget(0m);
				_due = null;
			}

			return;
		}

		var known = _events.Where(row => row.published <= candle.CloseTime).GroupBy(row => row.date).Select(group => group.OrderByDescending(row => row.published).First()).OrderBy(row => row.date);
		foreach (var row in known)
		{
			if (_seen.Contains(row.date) || date != row.date)
				continue;
			var closes = _dailyCloses.Where(pair => pair.Key < date).Select(pair => pair.Value).ToArray();
			if (closes.Length <= LookbackDays)
				continue;
			var change = (closes[^1] / closes[^(LookbackDays + 1)] - 1m) * 100m;
			if (Math.Abs(change) < ReversalThreshold || change == 0m)
				continue;
			_due = BusinessDay(row.date, HoldingDays);
			_seen.Add(row.date);
			ApplyTarget(change > 0m ? -Volume : Volume);
			break;
		}
	}

	private static DateTime BusinessDay(DateTime date, int offset)
	{
		while (offset != 0)
		{
			date = date.AddDays(Math.Sign(offset));
			if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
				offset -= Math.Sign(offset);
		}

		return date;
	}
}
