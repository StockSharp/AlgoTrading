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

/// <summary>Parabolic SAR Sentiment Divergence strategy.</summary>
public class ParabolicSarSentimentDivergenceStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pStartAf;
	private readonly StrategyParam<decimal> _pMaxAf;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string> _pSignalHistoryFile;
	private readonly StrategyParam<TimeSpan> _pSignalMaxAge;
	private readonly StrategyParam<int> _pDivergenceLookback;
	private int _cooldown;
	private readonly List<(DateTime published, decimal[] values)> _observations = [];
	private int _observationIndex;
	private ParabolicSar _sar;
	private decimal _fillPrice, _best;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ParabolicSarSentimentDivergenceStrategy()
	{
		_pStartAf = Param(nameof(StartAf), 0.02m)
		.SetRange(0.01m, 0.1m)

		.SetDisplay("Starting AF", "Starting acceleration factor for Parabolic SAR", "SAR Parameters");
		_pMaxAf = Param(nameof(MaxAf), 0.2m)
		.SetRange(0.1m, 0.5m)

		.SetDisplay("Maximum AF", "Maximum acceleration factor for Parabolic SAR", "SAR Parameters");
		_pCooldownBars = Param(nameof(CooldownBars), 24)
		.SetNotNegative()
		.SetDisplay("Cooldown Bars", "Closed candles to wait before another position change", "General");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSignalHistoryFile = Param<string>(nameof(SignalHistoryFile), (string)null).SetDisplay("SignalHistoryFile", "SignalHistoryFile", "Inputs");
		_pSignalMaxAge = Param(nameof(SignalMaxAge), TimeSpan.FromDays(1));
		_pDivergenceLookback = Param(nameof(DivergenceLookback), 5).SetRange(2, 50);
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) =>
		{
			if (Position != 0m)
				_fillPrice = _best = trade.Trade.Price;
		};
	}

	/// <summary>Start Af.</summary>
	public decimal StartAf
	{
		get => _pStartAf.Value;
		set => _pStartAf.Value = value;
	}

	/// <summary>Max Af.</summary>
	public decimal MaxAf
	{
		get => _pMaxAf.Value;
		set => _pMaxAf.Value = value;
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

	/// <summary>Divergence Lookback.</summary>
	public int DivergenceLookback
	{
		get => _pDivergenceLookback.Value;
		set => _pDivergenceLookback.Value = value;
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
		_pivots.Clear();
		_fillPrice = _best = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		LoadObservations();
		_sar = new ParabolicSar { Acceleration = StartAf, AccelerationStep = StartAf, AccelerationMax = MaxAf };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _sar);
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
		var line = CandleValue(_sar, candle);
		var row = ReadObservation(candle.OpenTime);
		if (row is null)
		{
			TradeSignals(false, false, true, true);
			return;
		}
		var divergence = Divergence();
		var ready = _pivots.Count >= DivergenceLookback * 2;
		_pivots.Add((candle.HighPrice, candle.LowPrice, row[0]));
		if (_pivots.Count > DivergenceLookback * 2)
			_pivots.RemoveAt(0);
		if (!ready || !_sar.IsFormed)
			return;
		if (Position != 0m)
			_best = Position > 0m ? Math.Max(_best, candle.ClosePrice) : Math.Min(_best, candle.ClosePrice);
		var longRisk = Position > 0m && (candle.ClosePrice <= _best * .98m || candle.ClosePrice >= _fillPrice * 1.02m);
		var shortRisk = Position < 0m && (candle.ClosePrice >= _best * 1.02m || candle.ClosePrice <= _fillPrice * .98m);
		TradeSignals(divergence > 0 && candle.ClosePrice > line, divergence < 0 && candle.ClosePrice < line,
			candle.ClosePrice < line || longRisk, candle.ClosePrice > line || shortRisk);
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

	private readonly List<(decimal high, decimal low, decimal rsi)> _pivots = [];
	private int Divergence()
	{
		var n = DivergenceLookback;
		if (_pivots.Count < n * 2)
			return 0;
		var old = _pivots.Take(n).ToArray();
		var recent = _pivots.Skip(n).ToArray();
		var oldLow = old.OrderBy(x => x.low).First();
		var newLow = recent.OrderBy(x => x.low).First();
		var oldHigh = old.OrderByDescending(x => x.high).First();
		var newHigh = recent.OrderByDescending(x => x.high).First();
		if (newLow.low < oldLow.low && newLow.rsi > oldLow.rsi)
			return 1;
		return newHigh.high > oldHigh.high && newHigh.rsi < oldHigh.rsi ? -1 : 0;
	}

}
