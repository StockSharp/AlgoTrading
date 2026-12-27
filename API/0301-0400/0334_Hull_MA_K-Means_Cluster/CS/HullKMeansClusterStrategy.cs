namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Charting;
using StockSharp.Messages;

/// <summary>Hull MA K-Means Cluster strategy.</summary>
public class HullKMeansClusterStrategy : Strategy
{
	private readonly StrategyParam<int> _pHullPeriod;
	private readonly StrategyParam<int> _pClusterDataLength;
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<decimal> _pAtrMultiplier;
	private HullMovingAverage _hull;
	private RelativeStrengthIndex _rsi;
	private AverageTrueRange _atr;
	private decimal? _previousHull, _previousPrice;
	private decimal _latestAtr, _fillPrice, _stopDistance;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public HullKMeansClusterStrategy()
	{
		_pHullPeriod = Param(nameof(HullPeriod), 9)
		.SetGreaterThanZero()
		.SetDisplay("Hull MA Period", "Period for Hull Moving Average", "Indicator Settings");
		_pClusterDataLength = Param(nameof(ClusterDataLength), 50)
		.SetGreaterThanZero()
		.SetDisplay("Cluster Data Length", "Number of periods to use for clustering", "Clustering Settings");
		_pRsiPeriod = Param(nameof(RsiPeriod), 14)
		.SetGreaterThanZero()
		.SetDisplay("RSI Period", "Period for RSI calculation as a clustering feature", "Indicator Settings");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pAtrPeriod = Param(nameof(AtrPeriod), 14).SetGreaterThanZero();
		_pAtrMultiplier = Param(nameof(AtrMultiplier), 2m).SetGreaterThanZero();
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) =>
		{
			if (Position != 0m)
			{
				_fillPrice = trade.Trade.Price;
				_stopDistance = _latestAtr * AtrMultiplier;
			}
		};
	}

	/// <summary>Hull Period.</summary>
	public int HullPeriod
	{
		get => _pHullPeriod.Value;
		set => _pHullPeriod.Value = value;
	}

	/// <summary>Cluster Data Length.</summary>
	public int ClusterDataLength
	{
		get => _pClusterDataLength.Value;
		set => _pClusterDataLength.Value = value;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Atr Multiplier.</summary>
	public decimal AtrMultiplier
	{
		get => _pAtrMultiplier.Value;
		set => _pAtrMultiplier.Value = value;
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
		_features.Clear();
		_previousHull = _previousPrice = null;
		_latestAtr = _fillPrice = _stopDistance = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (ClusterDataLength < 3)
			throw new InvalidOperationException("Clustering requires at least three observations.");
		_hull = new HullMovingAverage { Length = HullPeriod };
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
		_atr = new AverageTrueRange { Length = AtrPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _hull);
			Plot(CreateChartArea(), _atr);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var hull = CandleValue(_hull, candle);
		var rsi = CandleValue(_rsi, candle);
		_latestAtr = CandleValue(_atr, candle);
		var priorHull = _previousHull;
		var priorPrice = _previousPrice;
		_previousPrice = candle.ClosePrice;
		if (_hull.IsFormed)
			_previousHull = hull;
		if (!_rsi.IsFormed || priorPrice is not decimal price || price <= 0m)
			return;
		_features.Add([(candle.ClosePrice - price) / price, rsi / 100m, candle.TotalVolume]);
		if (_features.Count > ClusterDataLength)
			_features.RemoveAt(0);
		if (_features.Count < ClusterDataLength || !_hull.IsFormed || !_atr.IsFormed || priorHull is not decimal previous)
			return;
		var cluster = ClusterState();
		var stopped = _stopDistance > 0m && (Position > 0m ? candle.ClosePrice <= _fillPrice - _stopDistance : candle.ClosePrice >= _fillPrice + _stopDistance);
		TradeSignals(hull > previous && cluster > 0, hull < previous && cluster < 0, hull < previous || stopped, hull > previous || stopped);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (side != 0 && Math.Sign(Position) != side)
		{
			ApplyTarget(side * Volume);
			return;
		}
		if (Position > 0m ? closeLong : Position < 0m && closeShort)
			ApplyTarget(0m);
	}

	private readonly List<decimal[]> _features = [];
	private int ClusterState()
	{
		var rows = _features.Select(row => (decimal[])row.Clone()).ToArray();
		for (var feature = 0; feature < 3; feature++)
		{
			var min = rows.Min(row => row[feature]);
			var range = rows.Max(row => row[feature]) - min;
			foreach (var row in rows)
				row[feature] = range > 0m ? (row[feature] - min) / range : .5m;
		}
		var sorted = rows.OrderBy(row => row[0] + row[1]).ThenBy(row => row[2]).ToArray();
		var centers = new[] { (decimal[])sorted[0].Clone(), (decimal[])sorted[sorted.Length / 2].Clone(), (decimal[])sorted[^1].Clone() };
		int Nearest(decimal[] row)
		{
			var nearest = 0;
			var distance = decimal.MaxValue;
			for (var c = 0; c < 3; c++)
			{
				var squared = 0m;
				for (var j = 0; j < 3; j++)
					squared += (row[j] - centers[c][j]) * (row[j] - centers[c][j]);
				if (squared < distance)
				{
					distance = squared;
					nearest = c;
				}
			}
			return nearest;
		}
		for (var iteration = 0; iteration < 32; iteration++)
		{
			var sums = new decimal[3, 3];
			var counts = new int[3];
			foreach (var row in rows)
			{
				var cluster = Nearest(row);
				counts[cluster]++;
				for (var j = 0; j < 3; j++)
					sums[cluster, j] += row[j];
			}
			var changed = false;
			for (var c = 0; c < 3; c++)
			{
				if (counts[c] == 0)
					continue;
				for (var j = 0; j < 3; j++)
				{
					var coordinate = sums[c, j] / counts[c];
					changed |= coordinate != centers[c][j];
					centers[c][j] = coordinate;
				}
			}
			if (!changed)
				break;
		}
		var current = Nearest(rows[^1]);
		var ranking = Enumerable.Range(0, 3).OrderBy(c => centers[c][0] + centers[c][1]).ThenBy(c => centers[c][2]).ToArray();
		return current == ranking[0] ? -1 : current == ranking[2] ? 1 : 0;
	}

}
