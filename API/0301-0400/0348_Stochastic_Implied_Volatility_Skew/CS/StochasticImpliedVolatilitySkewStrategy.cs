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

/// <summary>Stochastic Implied Volatility Skew strategy.</summary>
public class StochasticImpliedVolatilitySkewStrategy : Strategy
{
	private readonly StrategyParam<int> _pStochLength;
	private readonly StrategyParam<int> _pStochK;
	private readonly StrategyParam<int> _pStochD;
	private readonly StrategyParam<int> _pIvPeriod;
	private readonly StrategyParam<decimal> _pStopLoss;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string> _pSignalHistoryFile;
	private readonly StrategyParam<TimeSpan> _pSignalMaxAge;
	private int _cooldown;
	private readonly List<(DateTime published, decimal[] values)> _observations = [];
	private int _observationIndex;
	private StochasticK _rawK;
	private SimpleMovingAverage _k, _d, _skew;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public StochasticImpliedVolatilitySkewStrategy()
	{
		_pStochLength = Param(nameof(StochLength), 14)
			.SetRange(5, 30)
			.SetDisplay("Stoch Length", "Period for stochastic oscillator", "Indicators");
		_pStochK = Param(nameof(StochK), 3)
			.SetRange(1, 10)
			.SetDisplay("Stoch %K", "Smoothing for stochastic %K line", "Indicators");
		_pStochD = Param(nameof(StochD), 3)
			.SetRange(1, 10)
			.SetDisplay("Stoch %D", "Smoothing for stochastic %D line", "Indicators");
		_pIvPeriod = Param(nameof(IvPeriod), 20)
			.SetRange(10, 50)
			.SetDisplay("IV Period", "Period for IV skew averaging", "Options");
		_pStopLoss = Param(nameof(StopLoss), 2m)
			.SetRange(1m, 5m)
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk Management");
		_pCooldownBars = Param(nameof(CooldownBars), 18)
			.SetNotNegative()
			.SetDisplay("Cooldown Bars", "Closed candles to wait before another position change", "General");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSignalHistoryFile = Param<string>(nameof(SignalHistoryFile), (string)null).SetDisplay("SignalHistoryFile", "SignalHistoryFile", "Inputs");
		_pSignalMaxAge = Param(nameof(SignalMaxAge), TimeSpan.FromDays(1));
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Stoch Length.</summary>
	public int StochLength
	{
		get => _pStochLength.Value;
		set => _pStochLength.Value = value;
	}

	/// <summary>Stoch K.</summary>
	public int StochK
	{
		get => _pStochK.Value;
		set => _pStochK.Value = value;
	}

	/// <summary>Stoch D.</summary>
	public int StochD
	{
		get => _pStochD.Value;
		set => _pStochD.Value = value;
	}

	/// <summary>Iv Period.</summary>
	public int IvPeriod
	{
		get => _pIvPeriod.Value;
		set => _pIvPeriod.Value = value;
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
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		LoadObservations();
		_rawK = new StochasticK { Length = StochLength };
		_k = new SimpleMovingAverage { Length = StochK };
		_d = new SimpleMovingAverage { Length = StochD };
		_skew = new SimpleMovingAverage { Length = IvPeriod };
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
			Plot(CreateChartArea(), _rawK);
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
		var rawK = CandleValue(_rawK, candle);
		var row = ReadObservation(candle.OpenTime);
		var mean = row is null ? 0m : NumberValue(_skew, row[1] - row[0], candle.OpenTime);
		if (!_rawK.IsFormed)
			return;
		var k = NumberValue(_k, rawK, candle.OpenTime);
		if (!_k.IsFormed)
			return;
		NumberValue(_d, k, candle.OpenTime);
		if (row is null)
		{
			TradeSignals(false, false, true, true);
			return;
		}
		if (!_d.IsFormed || !_skew.IsFormed)
			return;
		var skew = row[1] - row[0];
		TradeSignals(k < 25m && skew > mean, k > 75m && skew < mean, k >= 50m, k <= 50m);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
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
		if (lines.Length < 2 || lines[0].Trim() != "PublishedAt,SecurityId,CallIv,PutIv")
			throw new InvalidOperationException("SignalHistoryFile has an invalid header or contains no observations.");
		var keys = new HashSet<(DateTime, string)>();
		foreach (var line in lines.Skip(1))
		{
			var cells = line.Split(',').Select(x => x.Trim()).ToArray();
			if (cells.Length != 4
				|| !DateTime.TryParseExact(cells[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var published)
				|| published.Kind != DateTimeKind.Utc || string.IsNullOrWhiteSpace(cells[1])
				|| !keys.Add((published, cells[1].ToUpperInvariant())))
				throw new InvalidOperationException("SignalHistoryFile contains an invalid UTC publication or duplicate observation.");
			var values = new decimal[2];
			for (var i = 0; i < values.Length; i++)
				if (!decimal.TryParse(cells[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
					throw new InvalidOperationException("SignalHistoryFile contains a nonnumeric factor.");
			if (values[0] <= 0m || values[1] <= 0m)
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
