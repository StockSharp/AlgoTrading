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

/// <summary>Donchian Seasonal Filter strategy.</summary>
public class DonchianSeasonalStrategy : Strategy
{
	private readonly StrategyParam<int> _pDonchianPeriod;
	private readonly StrategyParam<decimal> _pSeasonalThreshold;
	private readonly StrategyParam<int> _pSeasonalDataCount;
	private readonly StrategyParam<int> _pSignalCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string> _pSeasonalityHistoryFile;
	private readonly StrategyParam<int> _pMinimumSeasonalSamples;
	private int _cooldown;
	private Highest _high;
	private Lowest _low;
	private decimal? _previousHigh, _previousLow;
	private readonly List<(DateTime month, decimal change)> _seasons = [];
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public DonchianSeasonalStrategy()
	{
		_pDonchianPeriod = Param(nameof(DonchianPeriod), 20)
			.SetDisplay("Donchian Period", "Donchian Channel period", "Donchian")

			.SetOptimize(10, 50, 5);
		_pSeasonalThreshold = Param(nameof(SeasonalThreshold), 0.5m)
			.SetDisplay("Seasonal Threshold", "Seasonal strength threshold for entry", "Seasonal")

			.SetOptimize(0.2m, 1.0m, 0.1m);
		_pSeasonalDataCount = Param(nameof(SeasonalDataCount), 5)
			.SetDisplay("Seasonal Years", "Years of seasonal data", "Seasonal")
			.SetGreaterThanZero()

			.SetOptimize(1, 10, 1);
		_pSignalCooldownBars = Param(nameof(SignalCooldownBars), 12)
			.SetNotNegative()
			.SetDisplay("Signal Cooldown Bars", "Closed candles to wait before a new breakout entry", "General");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(15).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSeasonalityHistoryFile = Param<string>(nameof(SeasonalityHistoryFile), (string)null).SetDisplay("SeasonalityHistoryFile", "SeasonalityHistoryFile", "Inputs");
		_pMinimumSeasonalSamples = Param(nameof(MinimumSeasonalSamples), 2).SetGreaterThanZero();
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Donchian Period.</summary>
	public int DonchianPeriod
	{
		get => _pDonchianPeriod.Value;
		set => _pDonchianPeriod.Value = value;
	}

	/// <summary>Seasonal Threshold.</summary>
	public decimal SeasonalThreshold
	{
		get => _pSeasonalThreshold.Value;
		set => _pSeasonalThreshold.Value = value;
	}

	/// <summary>Seasonal Data Count.</summary>
	public int SeasonalDataCount
	{
		get => _pSeasonalDataCount.Value;
		set => _pSeasonalDataCount.Value = value;
	}

	/// <summary>Signal Cooldown Bars.</summary>
	public int SignalCooldownBars
	{
		get => _pSignalCooldownBars.Value;
		set => _pSignalCooldownBars.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Seasonality History File.</summary>
	public string SeasonalityHistoryFile
	{
		get => _pSeasonalityHistoryFile.Value;
		set => _pSeasonalityHistoryFile.Value = value;
	}

	/// <summary>Minimum Seasonal Samples.</summary>
	public int MinimumSeasonalSamples
	{
		get => _pMinimumSeasonalSamples.Value;
		set => _pMinimumSeasonalSamples.Value = value;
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
		_previousHigh = _previousLow = null;
		_seasons.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		LoadSeasons();
		_high = new Highest { Length = DonchianPeriod };
		_low = new Lowest { Length = DonchianPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(2m, UnitTypes.Percent), new Unit(2m, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
			Plot(area, _high);
			Plot(area, _low);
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
		var high = NumberValue(_high, candle.HighPrice, candle.OpenTime);
		var low = NumberValue(_low, candle.LowPrice, candle.OpenTime);
		var previousHigh = _previousHigh;
		var previousLow = _previousLow;
		if (_high.IsFormed && _low.IsFormed)
		{
			_previousHigh = high;
			_previousLow = low;
		}
		if (previousHigh is not decimal upper || previousLow is not decimal lower)
			return;
		var currentMonth = new DateTime(candle.OpenTime.Year, candle.OpenTime.Month, 1, 0, 0, 0, DateTimeKind.Utc);
		var history = _seasons.Where(r => r.month.Month == currentMonth.Month
			&& r.month.Year < currentMonth.Year && r.month.Year >= currentMonth.Year - SeasonalDataCount).ToArray();
		var strength = history.Length >= MinimumSeasonalSamples ? history.Average(r => r.change) : 0m;
		TradeSignals(history.Length >= MinimumSeasonalSamples && strength > SeasonalThreshold && candle.ClosePrice > upper,
			history.Length >= MinimumSeasonalSamples && strength < -SeasonalThreshold && candle.ClosePrice < lower,
			candle.ClosePrice < (upper + lower) / 2m, candle.ClosePrice > (upper + lower) / 2m);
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
				_cooldown = SignalCooldownBars;
			}
		}
		else if (!cooling && side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = SignalCooldownBars;
		}
	}

	private void LoadSeasons()
	{
		if (string.IsNullOrWhiteSpace(SeasonalityHistoryFile) || !File.Exists(SeasonalityHistoryFile) || MinimumSeasonalSamples < 1)
			throw new InvalidOperationException("SeasonalityHistoryFile and a positive MinimumSeasonalSamples are required.");
		var lines = File.ReadAllLines(SeasonalityHistoryFile);
		if (lines.Length < 2 || lines[0].Trim() != "SecurityId,Month,Open,Close")
			throw new InvalidOperationException("SeasonalityHistoryFile requires SecurityId,Month,Open,Close.");
		var keys = new HashSet<(string, DateTime)>();
		foreach (var line in lines.Skip(1))
		{
			var row = line.Split(',').Select(v => v.Trim()).ToArray();
			if (row.Length != 4 || !DateTime.TryParseExact(row[1], "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
				|| !decimal.TryParse(row[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var open)
				|| !decimal.TryParse(row[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var close)
				|| open <= 0m || close <= 0m || string.IsNullOrWhiteSpace(row[0]) || !keys.Add((row[0].ToUpperInvariant(), month)))
				throw new InvalidOperationException("SeasonalityHistoryFile contains an invalid or duplicate monthly observation.");
			if (string.Equals(row[0], Security.Id, StringComparison.OrdinalIgnoreCase))
				_seasons.Add((DateTime.SpecifyKind(month, DateTimeKind.Utc), (close / open - 1m) * 100m));
		}
	}

}
