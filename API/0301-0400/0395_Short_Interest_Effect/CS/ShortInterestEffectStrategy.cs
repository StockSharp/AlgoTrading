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
using StockSharp.Configuration;
/// <summary>Short Interest Effect strategy.</summary>
public class ShortInterestEffectStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string[]> _pUniverse;
	private readonly StrategyParam<int> _pK;
	private readonly StrategyParam<string> _pFactorHistoryFile;
	private readonly StrategyParam<TimeSpan> _pMaxAge;
	private readonly StrategyParam<decimal> _pCapital;
	private readonly StrategyParam<decimal> _pMinTradeUsd;
	private Security[] _basket = [];
	private readonly Dictionary<Security, (DateTime open, DateTime closed, decimal first, decimal price)> _latest = [];
	private readonly Dictionary<Security, SortedDictionary<DateTime, decimal>> _history = [];
	private readonly Dictionary<Security, decimal> _targets = [];
	private readonly Dictionary<Security, IChartTradeElement> _tradeLayers = [];
	private readonly List<Order> _pending = [];
	private DateTime _lastBasketTime;
	private int _lastPeriod;
	private readonly List<(DateTime published, string id, decimal[] values)> _factors = [];
	/// <summary>Initializes the strategy parameters.</summary>
	public ShortInterestEffectStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Time frame for candles", "General");
		_pUniverse = Param<string[]>(nameof(Universe), []).SetDisplay("Universe", "Distinct tradable security IDs", "Strategy");
		_pK = Param(nameof(K), 1).SetDisplay("K", "Number of distinct instruments per ranked side", "Strategy");
		_pFactorHistoryFile = Param<string>(nameof(FactorHistoryFile), (string)null).SetDisplay("Factor History File", "Required file containing timestamped published inputs", "Strategy");
		_pMaxAge = Param(nameof(MaxAge), TimeSpan.FromDays(120)).SetDisplay("Max Age", "Maximum age of a published input", "Strategy");
		_pCapital = Param(nameof(Capital), 10000m).SetDisplay("Capital", "Gross allocation budget in the quote currency", "Strategy");
		_pMinTradeUsd = Param(nameof(MinTradeUsd), 200m).SetDisplay("Min Trade Usd", "Minimum nonzero target adjustment value", "Strategy");
		OwnTradeReceived += (_, trade) =>
		{
			if (_tradeLayers.TryGetValue(trade.Order.Security, out var layer))
			{
				var chart = GetChart();
				var data = chart.CreateData();
				data.Group(trade.Trade.ServerTime).Add(layer, trade);
				chart.Draw(data);
			}
			Reconcile();
		};
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Universe.</summary>
	public string[] Universe { get => _pUniverse.Value; set => _pUniverse.Value = value; }
	/// <summary>K.</summary>
	public int K { get => _pK.Value; set => _pK.Value = value; }
	/// <summary>Factor History File.</summary>
	public string FactorHistoryFile { get => _pFactorHistoryFile.Value; set => _pFactorHistoryFile.Value = value; }
	/// <summary>Max Age.</summary>
	public TimeSpan MaxAge { get => _pMaxAge.Value; set => _pMaxAge.Value = value; }
	/// <summary>Capital.</summary>
	public decimal Capital { get => _pCapital.Value; set => _pCapital.Value = value; }
	/// <summary>Min Trade Usd.</summary>
	public decimal MinTradeUsd { get => _pMinTradeUsd.Value; set => _pMinTradeUsd.Value = value; }

	/// <inheritdoc/>
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => ResolveInputs().Select(s => (s, CandleType));
	/// <inheritdoc/>
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_basket = [];
		_latest.Clear();
		_tradeLayers.Clear();
		_history.Clear();
		_targets.Clear();
		_pending.Clear();
		_lastBasketTime = default;
		_lastPeriod = 0;
		_factors.Clear();
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (Capital <= 0m || MinTradeUsd < 0m)
			throw new InvalidOperationException("A positive budget and a nonnegative minimum trade value are required.");
		_basket = ResolveInputs().ToArray();
		if (_basket.Length == 0 || _basket.Any(s => s.VolumeStep is not > 0m || s.MinVolume is not > 0m || s.MaxVolume is not > 0m))
			throw new InvalidOperationException("Configured instruments need positive native volume metadata.");
		foreach (var security in _basket)
			_history[security] = [];
		if (Universe is null || Universe.Length < 1 || Universe.Any(string.IsNullOrWhiteSpace) || Universe.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Universe.Length)
			throw new InvalidOperationException("Universe must contain distinct instrument IDs.");
		if (MaxAge <= TimeSpan.Zero || string.IsNullOrWhiteSpace(FactorHistoryFile) || !File.Exists(FactorHistoryFile))
			throw new InvalidOperationException("FactorHistoryFile and a positive MaxAge are required.");
		var lines = File.ReadAllLines(FactorHistoryFile);
		if (lines.Length < 2 || lines[0].Trim() != "PublishedAt,SecurityId,SharesShort,AverageDailyVolume")
			throw new InvalidOperationException("FactorHistoryFile has an invalid header or no observations.");
		var keys = new HashSet<(DateTime, string)>();
		foreach (var line in lines.Skip(1))
		{
			var row = line.Split(',').Select(cell => cell.Trim()).ToArray();
			if (row.Length != 4 || !DateTime.TryParseExact(row[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var published) || published.Kind != DateTimeKind.Utc || string.IsNullOrWhiteSpace(row[1]) || !keys.Add((published, row[1].ToUpperInvariant())))
				throw new InvalidOperationException("FactorHistoryFile contains an invalid or duplicate UTC publication.");
			var values = new decimal[2];
			for (var i = 0; i < values.Length; i++)
				if (!decimal.TryParse(row[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]) || (i == 0 ? values[i] < 0m : values[i] <= 0m))
					throw new InvalidOperationException("FactorHistoryFile contains an invalid factor.");
			_factors.Add((published, row[1], values));
		}

		if (K < 1 || _basket.Length < 2 * K)
			throw new InvalidOperationException("The universe must cover two distinct ranked sides.");
		foreach (var security in _basket)
		{
			var candles = SubscribeCandles(CandleType, security: security);
			if (CreateChartArea() is { } area)
			{
				area.Title = security.Id;
				DrawCandles(area, candles);
				_tradeLayers[security] = area.AddTrades();
			}
			candles.Bind(candle => ProcessBasketCandle(security, candle)).Start();
			Subscribe(new Subscription(DataType.Level1, security));
		}
	}

	private void ProcessBasketCandle(Security security, ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.ClosePrice <= 0m || _latest.TryGetValue(security, out var previous) && previous.open >= candle.OpenTime)
			return;
		_latest[security] = (candle.OpenTime, candle.CloseTime, candle.OpenPrice, candle.ClosePrice);
		_history[security][candle.OpenTime.Date] = candle.ClosePrice;
		if (_latest.Count != _basket.Length || _latest.Values.Any(row => row.open != candle.OpenTime) || _lastBasketTime >= candle.OpenTime || !IsFormedAndOnlineAndAllowTrading())
			return;
		_lastBasketTime = candle.OpenTime;
		var cutoff = _latest.Values.Min(row => row.closed);
		var period = candle.OpenTime.Year * 100 + candle.OpenTime.Month;
		if (_lastPeriod != period && SelectTargets(candle.OpenTime, cutoff))
			_lastPeriod = period;
		Reconcile();
	}

	private IEnumerable<Security> ResolveInputs()
	{
		foreach (var id in InputIds().Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase))
			yield return Security is not null && string.Equals(Security.Id, id, StringComparison.OrdinalIgnoreCase) ? Security : (Connector is null ? null : this.LookupById(id)) ?? new Security
			{
				Id = id
			};
	}

	private decimal Units(Security security, decimal budget) => Math.Floor(Math.Max(0m, budget) / _latest[security].price / security.VolumeStep.Value) * security.VolumeStep.Value;
	private void Reconcile()
	{
		if (ProcessState != ProcessStates.Started || !IsFormedAndOnlineAndAllowTrading() || _pending.Any(order => order.State is not (OrderStates.Done or OrderStates.Failed)))
			return;
		_pending.Clear();
		var changes = new List<(Security security, decimal delta)>();
		foreach (var security in _basket)
		{
			if (!_targets.TryGetValue(security, out var target) || !_latest.TryGetValue(security, out var current))
				continue;
			var delta = target - GetPositionValue(security, Portfolio).GetValueOrDefault();
			if (delta == 0m || target != 0m && Math.Abs(delta) * current.price < MinTradeUsd || Math.Abs(delta) < security.MinVolume.Value)
				continue;
			changes.Add((security, delta));
		}

		var selling = changes.Any(change => change.delta < 0m);
		var submissions = new List<Order>();
		foreach (var (security, delta) in changes.Where(change => !selling || change.delta < 0m))
		{
			var quantity = Math.Floor(Math.Min(Math.Abs(delta), security.MaxVolume.Value) / security.VolumeStep.Value) * security.VolumeStep.Value;
			if (quantity < security.MinVolume.Value)
				continue;
			submissions.Add(new Order { Security = security, Portfolio = Portfolio, Type = OrderTypes.Market, Side = delta > 0m ? Sides.Buy : Sides.Sell, Volume = quantity });
		}

		_pending.AddRange(submissions);
		foreach (var order in submissions)
			RegisterOrder(order);
	}

	private IEnumerable<string> InputIds() => Universe ?? [];
	private decimal[] ReadFactor(Security security, DateTime cutoff)
	{
		var rows = _factors.Where(row => string.Equals(row.id, security.Id, StringComparison.OrdinalIgnoreCase) && row.published <= cutoff).OrderByDescending(row => row.published).ToArray();
		return rows.Length > 0 && cutoff - rows[0].published <= MaxAge ? rows[0].values : null;
	}

	private bool TryScore(Security security, DateTime time, DateTime cutoff, out decimal score)
	{
		score = 0m;
		var closes = _history[security].Where(row => row.Key < time.Date).Select(row => row.Value).ToArray();
		var values = ReadFactor(security, cutoff);
		if (values is null)
			return false;
		score = -values[0] / values[1];
		return true;
	}

	private bool SelectTargets(DateTime time, DateTime cutoff)
	{
		var scores = new List<(Security security, decimal score)>();
		foreach (var security in _basket)
		{
			if (!TryScore(security, time, cutoff, out var score))
			{
				foreach (var instrument in _basket)
					_targets[instrument] = 0m;
				return false;
			}

			scores.Add((security, score));
		}

		foreach (var security in _basket)
			_targets[security] = 0m;
		var ranked = scores.OrderByDescending(row => row.score).ThenBy(row => row.security.Id, StringComparer.Ordinal).ToArray();
		if (ranked[0].score == ranked[^1].score)
			return true;
		var count = K;
		var budget = Capital / (2m * count);
		foreach (var row in ranked.Take(count))
			_targets[row.security] = Units(row.security, budget);
		foreach (var row in ranked.TakeLast(count))
			_targets[row.security] = -Units(row.security, budget);
		return true;
	}
}
