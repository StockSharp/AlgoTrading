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

/// <summary>Bollinger K-Means Cluster strategy.</summary>
public class BollingerKMeansStrategy : Strategy
{
	private readonly StrategyParam<int> _pBollingerLength;
	private readonly StrategyParam<decimal> _pBollingerDeviation;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pKMeansHistoryLength;
	private BollingerBands _bands;
	private RelativeStrengthIndex _rsi;
	private AverageTrueRange _atr;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BollingerKMeansStrategy()
	{
		_pBollingerLength = Param(nameof(BollingerLength), 20)
		.SetDisplay("Bollinger Length", "Length of the Bollinger Bands indicator", "Indicators")

		.SetOptimize(10, 50, 5);
		_pBollingerDeviation = Param(nameof(BollingerDeviation), 2.0m)
		.SetDisplay("Bollinger Deviation", "Standard deviation multiplier for Bollinger Bands", "Indicators")

		.SetOptimize(1.0m, 3.0m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pKMeansHistoryLength = Param(nameof(KMeansHistoryLength), 50)
		.SetDisplay("K-Means History Length", "Length of history for K-Means clustering", "Clustering")

		.SetOptimize(30, 100, 10);
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Bollinger Length.</summary>
	public int BollingerLength
	{
		get => _pBollingerLength.Value;
		set => _pBollingerLength.Value = value;
	}

	/// <summary>Bollinger Deviation.</summary>
	public decimal BollingerDeviation
	{
		get => _pBollingerDeviation.Value;
		set => _pBollingerDeviation.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>KMeans History Length.</summary>
	public int KMeansHistoryLength
	{
		get => _pKMeansHistoryLength.Value;
		set => _pKMeansHistoryLength.Value = value;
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
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (KMeansHistoryLength < 3)
			throw new InvalidOperationException("Clustering requires at least three observations.");
		_bands = new BollingerBands { Length = BollingerLength, Width = BollingerDeviation };
		_rsi = new RelativeStrengthIndex { Length = 14 };
		_atr = new AverageTrueRange { Length = 14 };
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
			Plot(area, _bands);
			Plot(CreateChartArea(), _rsi);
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
		var bands = (BollingerBandsValue)_bands.Process(candle);
		var rsi = CandleValue(_rsi, candle);
		var atr = CandleValue(_atr, candle);
		if (!_rsi.IsFormed)
			return;
		_features.Add([candle.ClosePrice, rsi / 100m, candle.TotalVolume]);
		if (_features.Count > KMeansHistoryLength)
			_features.RemoveAt(0);
		if (!_bands.IsFormed || !_atr.IsFormed || _features.Count < KMeansHistoryLength
			|| bands.MovingAverage is not decimal middle || bands.UpBand is not decimal high || bands.LowBand is not decimal low)
			return;
		var cluster = ClusterState();
		var buffer = Math.Max(atr * .1m, Security.PriceStep ?? 0m);
		TradeSignals(candle.ClosePrice < low - buffer && cluster < 0, candle.ClosePrice > high + buffer && cluster > 0,
			candle.ClosePrice > middle, candle.ClosePrice < middle);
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
