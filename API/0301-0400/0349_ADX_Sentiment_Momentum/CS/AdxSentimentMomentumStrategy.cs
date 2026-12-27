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
using StockSharp.Charting;
using StockSharp.Messages;

/// <summary>ADX Sentiment Momentum strategy.</summary>
public class AdxSentimentMomentumStrategy : Strategy
{
	private readonly StrategyParam<int> _pAdxPeriod;
	private readonly StrategyParam<decimal> _pAdxThreshold;
	private readonly StrategyParam<int> _pSentimentPeriod;
	private readonly StrategyParam<decimal> _pStopLoss;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string> _pSignalHistoryFile;
	private readonly StrategyParam<TimeSpan> _pSignalMaxAge;
	private int _cooldown;
	private readonly List<(DateTime published, decimal[] values)> _observations = [];
	private int _observationIndex;
	private AverageDirectionalIndex _adx;
	private readonly Queue<decimal> _sentiment = [];
	private decimal? _previousPlus, _previousMinus;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AdxSentimentMomentumStrategy()
	{
		_pAdxPeriod = Param(nameof(AdxPeriod), 14)
			.SetRange(5, 30)
			.SetDisplay("ADX Period", "Period for ADX calculation", "Indicators");
		_pAdxThreshold = Param(nameof(AdxThreshold), 25m)
			.SetRange(15m, 35m)
			.SetDisplay("ADX Threshold", "Threshold for strong trend identification", "Indicators");
		_pSentimentPeriod = Param(nameof(SentimentPeriod), 5)
			.SetRange(3, 10)
			.SetDisplay("Sentiment Period", "Period for sentiment momentum calculation", "Sentiment");
		_pStopLoss = Param(nameof(StopLoss), 2m)
			.SetRange(1m, 5m)
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk Management");
		_pCooldownBars = Param(nameof(CooldownBars), 24)
			.SetNotNegative()
			.SetDisplay("Cooldown Bars", "Closed candles to wait before another position change", "General");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSignalHistoryFile = Param<string>(nameof(SignalHistoryFile), (string)null).SetDisplay("SignalHistoryFile", "SignalHistoryFile", "Inputs");
		_pSignalMaxAge = Param(nameof(SignalMaxAge), TimeSpan.FromDays(1));
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Adx Period.</summary>
	public int AdxPeriod
	{
		get => _pAdxPeriod.Value;
		set => _pAdxPeriod.Value = value;
	}

	/// <summary>Adx Threshold.</summary>
	public decimal AdxThreshold
	{
		get => _pAdxThreshold.Value;
		set => _pAdxThreshold.Value = value;
	}

	/// <summary>Sentiment Period.</summary>
	public int SentimentPeriod
	{
		get => _pSentimentPeriod.Value;
		set => _pSentimentPeriod.Value = value;
	}

	/// <summary>Stop Loss.</summary>
	public decimal StopLoss
	{
		get => _pStopLoss.Value;
		set => _pStopLoss.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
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
		_cooldown = 0;
		_observations.Clear();
		_observationIndex = -1;
		_sentiment.Clear();
		_previousPlus = _previousMinus = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		LoadObservations();
		_adx = new AverageDirectionalIndex { Length = AdxPeriod };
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
			Plot(CreateChartArea(), _adx);
		}
	}

	private void Plot(IChartArea area, IIndicator indicator)
	{
		var element = DrawIndicator(area, indicator);
		indicator.Changed += (_, value) =>
		{
			var data = area.Chart.CreateData();
			data.Group(value.Time).Add(element, value);
			area.Chart.Draw(data);
		};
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var result = (AverageDirectionalIndexValue)_adx.Process(candle);
		var row = ReadObservation(candle.OpenTime);
		if (row is null)
		{
			TradeSignals(false, false, true, true);
			return;
		}
		_sentiment.Enqueue(row[0]);
		if (_sentiment.Count <= SentimentPeriod)
			return;
		var momentum = row[0] - _sentiment.Dequeue();
		if (!_adx.IsFormed || result.MovingAverage is not decimal strength || result.Dx.Plus is not decimal plus || result.Dx.Minus is not decimal minus)
			return;
		var previousPlus = _previousPlus;
		var previousMinus = _previousMinus;
		_previousPlus = plus;
		_previousMinus = minus;
		if (previousPlus is not decimal priorPlus || previousMinus is not decimal priorMinus)
			return;
		TradeSignals(strength >= AdxThreshold && priorPlus <= priorMinus && plus > minus && momentum > 0m,
			strength >= AdxThreshold && priorPlus >= priorMinus && plus < minus && momentum < 0m,
			strength < 20m || momentum < 0m, strength < 20m || momentum > 0m);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (!cooling && side != 0 && Math.Sign(Position) != side)
		{
			ApplyTarget(side * Volume);
			_cooldown = CooldownBars;
			return;
		}
		if (Position != 0m)
		{
			if (Position > 0m ? closeLong : closeShort)
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
		}
		else if (!cooling && side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = CooldownBars;
		}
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
