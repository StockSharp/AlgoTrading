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

/// <summary>Country Value Factor strategy.</summary>
public class CountryValueFactorStrategy : Strategy
{
	private readonly StrategyParam<string[]> _pUniverse;
	private readonly StrategyParam<string> _pCapeHistoryFile;
	private readonly StrategyParam<int> _pSelectionCount;
	private readonly StrategyParam<decimal> _pMinTradeUsd;
	private readonly StrategyParam<DataType> _pCandleType;

	private Security[] _basket = [];
	private readonly Dictionary<Security, (DateTime time, decimal price)> _latest = [];
	private readonly Dictionary<Security, decimal> _targets = [];
	private readonly Dictionary<Security, IChartTradeElement> _tradeLayers = [];
	private readonly List<Order> _pending = [];
	private DateTime _lastBasketTime;
	private int _lastMonth;
	private readonly List<(DateTime published, string id, decimal cape)> _caps = [];

	/// <summary>Initializes the strategy parameters.</summary>
	public CountryValueFactorStrategy()
	{
		_pUniverse = Param(nameof(Universe), Array.Empty<string>());
		_pCapeHistoryFile = Param<string>(nameof(CapeHistoryFile), (string)null).SetDisplay("CapeHistoryFile", "CapeHistoryFile", "Inputs");
		_pSelectionCount = Param(nameof(SelectionCount), 1).SetGreaterThanZero();
		_pMinTradeUsd = Param(nameof(MinTradeUsd), 200m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame());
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

	/// <summary>Universe.</summary>
	public string[] Universe
	{
		get => _pUniverse.Value;
		set => _pUniverse.Value = value;
	}

	/// <summary>Cape History File.</summary>
	public string CapeHistoryFile
	{
		get => _pCapeHistoryFile.Value;
		set => _pCapeHistoryFile.Value = value;
	}

	/// <summary>Selection Count.</summary>
	public int SelectionCount
	{
		get => _pSelectionCount.Value;
		set => _pSelectionCount.Value = value;
	}

	/// <summary>Min Trade Usd.</summary>
	public decimal MinTradeUsd
	{
		get => _pMinTradeUsd.Value;
		set => _pMinTradeUsd.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> ResolveInputs().Select(s => (s, CandleType));

	/// <inheritdoc />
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
		_targets.Clear();
		_pending.Clear();
		_lastBasketTime = default;
		_lastMonth = 0;
		_caps.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();

		_basket = ResolveInputs().ToArray();
		if (_basket.Length == 0 || _basket.Any(s => s.VolumeStep is not > 0m || s.MinVolume is not > 0m || s.MaxVolume is not > 0m))
			throw new InvalidOperationException("Configured instruments need positive native volume metadata.");

		if (Universe is null || Universe.Length == 0 || Universe.Any(string.IsNullOrWhiteSpace)
			|| Universe.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Universe.Length || SelectionCount < 1 || SelectionCount > Universe.Length)
			throw new InvalidOperationException("Universe must contain distinct instrument IDs and cover SelectionCount.");
		LoadCape();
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
		}
	}


	private void ProcessBasketCandle(Security security, ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.ClosePrice <= 0m
			|| _latest.TryGetValue(security, out var previous) && previous.time >= candle.OpenTime)
			return;
		_latest[security] = (candle.OpenTime, candle.ClosePrice);
		if (_latest.Count != _basket.Length || _latest.Values.Any(row => row.time != candle.OpenTime)
			|| _lastBasketTime >= candle.OpenTime || !IsFormedAndOnlineAndAllowTrading())
			return;
		_lastBasketTime = candle.OpenTime;
		var month = candle.OpenTime.Year * 100 + candle.OpenTime.Month;
		if (_lastMonth != month && SelectTargets(candle.OpenTime))
			_lastMonth = month;
		Reconcile();
	}

	private IEnumerable<Security> ResolveInputs()
	{
		foreach (var id in InputIds().Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase))
			yield return Security is not null && string.Equals(Security.Id, id, StringComparison.OrdinalIgnoreCase)
				? Security : (Connector is null ? null : this.LookupById(id)) ?? new Security { Id = id };
	}

	private decimal Units(Security security, decimal budget)
		=> Math.Floor(Math.Max(0m, budget) / _latest[security].price / security.VolumeStep.Value) * security.VolumeStep.Value;

	private void Reconcile()
	{
		if (ProcessState != ProcessStates.Started || !IsFormedAndOnlineAndAllowTrading()
			|| _pending.Any(order => order.State is not (OrderStates.Done or OrderStates.Failed)))
			return;
		_pending.Clear();
		var changes = new List<(Security security, decimal delta)>();
		foreach (var security in _basket)
		{
			if (!_targets.TryGetValue(security, out var target) || !_latest.TryGetValue(security, out var current))
				continue;
			var position = GetPositionValue(security, Portfolio).GetValueOrDefault();
			var delta = target - position;
			if (delta == 0m || target != 0m && Math.Abs(delta) * current.price < MinTradeUsd)
				continue;
			if (Math.Abs(delta) < security.MinVolume.Value)
				continue;
			changes.Add((security, delta));
		}
		var selling = changes.Any(change => change.delta < 0m);
		var submissions = new List<Order>();
		foreach (var (security, delta) in changes.Where(change => !selling || change.delta < 0m))
		{
			var step = security.VolumeStep.Value;
			var quantity = Math.Floor(Math.Min(Math.Abs(delta), security.MaxVolume.Value) / step) * step;
			if (quantity < security.MinVolume.Value)
				continue;
			var order = new Order
			{
				Security = security, Portfolio = Portfolio, Type = OrderTypes.Market,
				Side = delta > 0m ? Sides.Buy : Sides.Sell, Volume = quantity,
			};
			submissions.Add(order);
		}
		_pending.AddRange(submissions);
		foreach (var order in submissions)
			RegisterOrder(order);
	}

	private IEnumerable<string> InputIds() => Universe ?? [];

	private void LoadCape()
	{
		if (string.IsNullOrWhiteSpace(CapeHistoryFile) || !File.Exists(CapeHistoryFile))
			throw new InvalidOperationException("CapeHistoryFile is required; CAPE cannot be derived from OHLC.");
		var lines = File.ReadAllLines(CapeHistoryFile);
		if (lines.Length < 2 || lines[0].Trim() != "PublishedAt,SecurityId,Cape")
			throw new InvalidOperationException("CapeHistoryFile requires PublishedAt,SecurityId,Cape.");
		var keys = new HashSet<(DateTime, string)>();
		foreach (var line in lines.Skip(1))
		{
			var row = line.Split(',').Select(c => c.Trim()).ToArray();
			if (row.Length != 3 || !DateTime.TryParseExact(row[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)
				|| time.Kind != DateTimeKind.Utc || string.IsNullOrWhiteSpace(row[1])
				|| !decimal.TryParse(row[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var cape)
				|| cape <= 0m || !keys.Add((time, row[1].ToUpperInvariant())))
				throw new InvalidOperationException("CapeHistoryFile contains an invalid or duplicate published CAPE value.");
			_caps.Add((time, row[1], cape));
		}
	}

	private bool SelectTargets(DateTime time)
	{
		var eligible = new List<(Security security, decimal cape)>();
		foreach (var security in _basket)
		{
			var rows = _caps.Where(r => string.Equals(r.id, security.Id, StringComparison.OrdinalIgnoreCase) && r.published <= time)
				.OrderByDescending(r => r.published).ToArray();
			if (rows.Length > 0)
				eligible.Add((security, rows[0].cape));
		}
		if (eligible.Count < SelectionCount)
			return false;
		var selected = eligible.OrderBy(r => r.cape).ThenBy(r => r.security.Id, StringComparer.Ordinal).Take(SelectionCount).Select(r => r.security).ToHashSet();
		var budget = Math.Max(Portfolio.CurrentValue ?? 0m, 0m) / SelectionCount;
		foreach (var security in _basket)
			_targets[security] = selected.Contains(security) ? Units(security, budget) : 0m;
		return true;
	}

}
