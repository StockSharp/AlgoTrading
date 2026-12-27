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

/// <summary>Ichimoku Implied Volatility strategy.</summary>
public class IchimokuWithImpliedVolatilityStrategy : Strategy
{
	private readonly StrategyParam<int> _pTenkanPeriod;
	private readonly StrategyParam<int> _pKijunPeriod;
	private readonly StrategyParam<int> _pSenkouSpanBPeriod;
	private readonly StrategyParam<int> _pIVPeriod;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string> _pSignalHistoryFile;
	private readonly StrategyParam<TimeSpan> _pSignalMaxAge;
	private int _cooldown;
	private readonly List<(DateTime published, decimal[] values)> _observations = [];
	private int _observationIndex;
	private Ichimoku _cloud;
	private SimpleMovingAverage _ivMean;
	private bool _previousBull, _previousBear;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public IchimokuWithImpliedVolatilityStrategy()
	{
		_pTenkanPeriod = Param(nameof(TenkanPeriod), 9)
		.SetGreaterThanZero()
		.SetDisplay("Tenkan-Sen Period", "Tenkan-Sen (Conversion Line) period", "Ichimoku Settings")

		.SetOptimize(5, 13, 2);
		_pKijunPeriod = Param(nameof(KijunPeriod), 26)
		.SetGreaterThanZero()
		.SetDisplay("Kijun-Sen Period", "Kijun-Sen (Base Line) period", "Ichimoku Settings")

		.SetOptimize(20, 30, 2);
		_pSenkouSpanBPeriod = Param(nameof(SenkouSpanBPeriod), 52)
		.SetGreaterThanZero()
		.SetDisplay("Senkou Span B Period", "Senkou Span B (2nd Leading Span) period", "Ichimoku Settings")

		.SetOptimize(40, 60, 4);
		_pIVPeriod = Param(nameof(IVPeriod), 20)
		.SetGreaterThanZero()
		.SetDisplay("IV Period", "Implied Volatility averaging period", "Volatility Settings")

		.SetOptimize(10, 30, 5);
		_pCooldownBars = Param(nameof(CooldownBars), 24)
		.SetNotNegative()
		.SetDisplay("Cooldown Bars", "Closed candles to wait before another position change", "General");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSignalHistoryFile = Param<string>(nameof(SignalHistoryFile), (string)null).SetDisplay("SignalHistoryFile", "SignalHistoryFile", "Inputs");
		_pSignalMaxAge = Param(nameof(SignalMaxAge), TimeSpan.FromDays(1));
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Tenkan Period.</summary>
	public int TenkanPeriod
	{
		get => _pTenkanPeriod.Value;
		set => _pTenkanPeriod.Value = value;
	}

	/// <summary>Kijun Period.</summary>
	public int KijunPeriod
	{
		get => _pKijunPeriod.Value;
		set => _pKijunPeriod.Value = value;
	}

	/// <summary>Senkou Span BPeriod.</summary>
	public int SenkouSpanBPeriod
	{
		get => _pSenkouSpanBPeriod.Value;
		set => _pSenkouSpanBPeriod.Value = value;
	}

	/// <summary>IVPeriod.</summary>
	public int IVPeriod
	{
		get => _pIVPeriod.Value;
		set => _pIVPeriod.Value = value;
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
		_previousBull = _previousBear = false;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		LoadObservations();
		_cloud = new Ichimoku();
		_cloud.Tenkan.Length = TenkanPeriod;
		_cloud.Kijun.Length = KijunPeriod;
		_cloud.SenkouB.Length = SenkouSpanBPeriod;
		_ivMean = new SimpleMovingAverage { Length = IVPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _cloud);
			Plot(CreateChartArea(), _ivMean);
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
		var cloud = (IchimokuValue)_cloud.Process(candle);
		var row = ReadObservation(candle.OpenTime);
		if (row is null)
		{
			TradeSignals(false, false, true, true);
			return;
		}
		var mean = NumberValue(_ivMean, row[0], candle.OpenTime);
		if (!_cloud.IsFormed || !_ivMean.IsFormed || cloud.Tenkan is not decimal tenkan || cloud.Kijun is not decimal kijun
			|| cloud.SenkouA is not decimal a || cloud.SenkouB is not decimal b)
			return;
		var high = Math.Max(a, b);
		var low = Math.Min(a, b);
		var bull = candle.ClosePrice > high && tenkan > kijun && row[0] > mean;
		var bear = candle.ClosePrice < low && tenkan < kijun && row[0] > mean;
		var buy = bull && !_previousBull;
		var sell = bear && !_previousBear;
		_previousBull = bull;
		_previousBear = bear;
		TradeSignals(buy, sell, candle.ClosePrice <= high || candle.ClosePrice < kijun, candle.ClosePrice >= low || candle.ClosePrice > kijun);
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
		if (lines.Length < 2 || lines[0].Trim() != "PublishedAt,SecurityId,ImpliedVolatility")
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
			if (values[0] <= 0m)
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
