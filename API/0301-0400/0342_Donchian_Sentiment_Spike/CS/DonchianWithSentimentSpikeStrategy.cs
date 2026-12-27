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

/// <summary>Donchian Sentiment Spike strategy.</summary>
public class DonchianWithSentimentSpikeStrategy : Strategy
{
	private readonly StrategyParam<int> _pDonchianPeriod;
	private readonly StrategyParam<int> _pSentimentPeriod;
	private readonly StrategyParam<decimal> _pSentimentMultiplier;
	private readonly StrategyParam<decimal> _pStopLoss;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string> _pSignalHistoryFile;
	private readonly StrategyParam<TimeSpan> _pSignalMaxAge;
	private readonly List<(DateTime published, decimal[] values)> _observations = [];
	private int _observationIndex;
	private Highest _high;
	private Lowest _low;
	private SimpleMovingAverage _mean;
	private StandardDeviation _sd;
	private decimal? _previousHigh, _previousLow;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public DonchianWithSentimentSpikeStrategy()
	{
		_pDonchianPeriod = Param(nameof(DonchianPeriod), 20)
		.SetGreaterThanZero()
		.SetDisplay("Donchian Period", "Donchian channel period", "Donchian Settings")

		.SetOptimize(10, 30, 5);
		_pSentimentPeriod = Param(nameof(SentimentPeriod), 20)
		.SetGreaterThanZero()
		.SetDisplay("Sentiment Period", "Sentiment averaging period", "Sentiment Settings")

		.SetOptimize(10, 30, 5);
		_pSentimentMultiplier = Param(nameof(SentimentMultiplier), 2m)
		.SetGreaterThanZero()
		.SetDisplay("Sentiment StdDev Multiplier", "Multiplier for sentiment standard deviation", "Sentiment Settings")

		.SetOptimize(1m, 3m, 0.5m);
		_pStopLoss = Param(nameof(StopLoss), 2m)
		.SetGreaterThanZero()
		.SetDisplay("Stop Loss (%)", "Stop Loss percentage from entry price", "Risk Management")

		.SetOptimize(1m, 3m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSignalHistoryFile = Param<string>(nameof(SignalHistoryFile), (string)null).SetDisplay("SignalHistoryFile", "SignalHistoryFile", "Inputs");
		_pSignalMaxAge = Param(nameof(SignalMaxAge), TimeSpan.FromDays(1));
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Donchian Period.</summary>
	public int DonchianPeriod
	{
		get => _pDonchianPeriod.Value;
		set => _pDonchianPeriod.Value = value;
	}

	/// <summary>Sentiment Period.</summary>
	public int SentimentPeriod
	{
		get => _pSentimentPeriod.Value;
		set => _pSentimentPeriod.Value = value;
	}

	/// <summary>Sentiment Multiplier.</summary>
	public decimal SentimentMultiplier
	{
		get => _pSentimentMultiplier.Value;
		set => _pSentimentMultiplier.Value = value;
	}

	/// <summary>Stop Loss.</summary>
	public decimal StopLoss
	{
		get => _pStopLoss.Value;
		set => _pStopLoss.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Signal History File.</summary>
	public string SignalHistoryFile
	{
		get => _pSignalHistoryFile.Value;
		set => _pSignalHistoryFile.Value = value;
	}

	/// <summary>Signal Max Age.</summary>
	public TimeSpan SignalMaxAge
	{
		get => _pSignalMaxAge.Value;
		set => _pSignalMaxAge.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> Security is null ? [] : [(Security, CandleType)];

	/// <inheritdoc />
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
		_previousHigh = _previousLow = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		LoadObservations();
		_high = new Highest { Length = DonchianPeriod };
		_low = new Lowest { Length = DonchianPeriod };
		_mean = new SimpleMovingAverage { Length = SentimentPeriod };
		_sd = new StandardDeviation { Length = SentimentPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(2m, UnitTypes.Percent), new Unit(StopLoss, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
		foreach (var field in new[] { Level1Fields.BestBidPrice, Level1Fields.BestAskPrice })
		{
			var quotes = new Subscription(DataType.Level1, Security);
			quotes.MarketData.BuildField = field;
			SubscribeLevel1(quotes).Start();
		}
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
	}

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading()
		&& (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

	private void ApplyTarget(decimal target)
	{
		var delta = target - Position;
		if (delta > 0m)
			_pendingOrder = BuyMarket(delta);
		else if (delta < 0m)
			_pendingOrder = SellMarket(-delta);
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
		var high = NumberValue(_high, candle.HighPrice, candle.OpenTime);
		var low = NumberValue(_low, candle.LowPrice, candle.OpenTime);
		var previousHigh = _previousHigh;
		var previousLow = _previousLow;
		if (_high.IsFormed && _low.IsFormed)
		{
			_previousHigh = high;
			_previousLow = low;
		}
		var row = ReadObservation(candle.OpenTime);
		if (row is null)
		{
			TradeSignals(false, false, true, true);
			return;
		}
		var mean = NumberValue(_mean, row[0], candle.OpenTime);
		var sd = NumberValue(_sd, row[0], candle.OpenTime);
		if (!_mean.IsFormed || !_sd.IsFormed || previousHigh is not decimal upper || previousLow is not decimal lower)
			return;
		TradeSignals(candle.ClosePrice > upper && row[0] > mean + SentimentMultiplier * sd,
			candle.ClosePrice < lower && row[0] < mean - SentimentMultiplier * sd,
			candle.ClosePrice < (upper + lower) / 2m || row[0] < 0m,
			candle.ClosePrice > (upper + lower) / 2m || row[0] > 0m);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (side != 0 && Math.Sign(Position) != side)
			ApplyTarget(side * Volume);
		else if (Position > 0m && closeLong || Position < 0m && closeShort)
			ApplyTarget(0m);
	}

	private void LoadObservations()
	{
		if (string.IsNullOrWhiteSpace(SignalHistoryFile) || !File.Exists(SignalHistoryFile) || SignalMaxAge <= TimeSpan.Zero)
			throw new InvalidOperationException("SignalHistoryFile and a positive SignalMaxAge are required.");
		var lines = File.ReadAllLines(SignalHistoryFile);
		if (lines.Length < 2 || lines[0].Trim() != "PublishedAt,SecurityId,Sentiment")
			throw new InvalidOperationException("SignalHistoryFile has an invalid header or contains no observations.");
		var keys = new HashSet<(DateTime, string)>();
		foreach (var line in lines.Skip(1))
		{
			var cells = line.Split(',').Select(x => x.Trim()).ToArray();
			if (cells.Length != 3
				|| !DateTime.TryParseExact(cells[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var published)
				|| published.Kind != DateTimeKind.Utc || string.IsNullOrWhiteSpace(cells[1])
				|| !keys.Add((published, cells[1].ToUpperInvariant())))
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
		return time - row.published <= SignalMaxAge ? row.values : null;
	}

}
