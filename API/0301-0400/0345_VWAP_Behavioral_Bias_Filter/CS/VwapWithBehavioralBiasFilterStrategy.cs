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

/// <summary>VWAP Behavioral Bias Filter strategy.</summary>
public class VwapWithBehavioralBiasFilterStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pBiasThreshold;
	private readonly StrategyParam<int> _pBiasWindowSize;
	private readonly StrategyParam<decimal> _pStopLoss;
	private readonly StrategyParam<DataType> _pCandleType;
	private decimal _weighted, _volume;
	private readonly Queue<decimal> _movements = [];
	private DateTime _lastTime;
	private IChartLineElement _vwapLine;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public VwapWithBehavioralBiasFilterStrategy()
	{
		_pBiasThreshold = Param(nameof(BiasThreshold), 0.5m)
		.SetGreaterThanZero()
		.SetDisplay("Bias Threshold", "Threshold for behavioral bias", "Behavioral Settings")

		.SetOptimize(0.3m, 0.7m, 0.1m);
		_pBiasWindowSize = Param(nameof(BiasWindowSize), 20)
		.SetGreaterThanZero()
		.SetDisplay("Bias Window Size", "Window size for behavioral bias calculation", "Behavioral Settings")

		.SetOptimize(10, 30, 5);
		_pStopLoss = Param(nameof(StopLoss), 2m)
		.SetGreaterThanZero()
		.SetDisplay("Stop Loss (%)", "Stop Loss percentage from entry price", "Risk Management")

		.SetOptimize(1m, 3m, 0.5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Bias Threshold.</summary>
	public decimal BiasThreshold
	{
		get => _pBiasThreshold.Value;
		set => _pBiasThreshold.Value = value;
	}

	/// <summary>Bias Window Size.</summary>
	public int BiasWindowSize
	{
		get => _pBiasWindowSize.Value;
		set => _pBiasWindowSize.Value = value;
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
		_vwapLine = null;
		_lastTime = default;
		_pendingOrder = null;
		_weighted = _volume = 0m;
		_movements.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();

		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(0m, UnitTypes.Absolute), new Unit(StopLoss, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
			_vwapLine = area.Chart.CreateLineElement();
			_vwapLine.FullTitle = "VWAP";
			area.Chart.AddElement(area, _vwapLine);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_weighted += (candle.HighPrice + candle.LowPrice + candle.ClosePrice) / 3m * candle.TotalVolume;
		_volume += candle.TotalVolume;
		var vwap = _volume > 0m ? _weighted / _volume : candle.ClosePrice;
		if (_vwapLine is not null)
		{
			var chart = GetChart();
			var data = chart.CreateData();
			data.Group(candle.OpenTime).Add(_vwapLine, (double)vwap, double.NaN);
			chart.Draw(data);
		}
		_movements.Enqueue(candle.OpenPrice == 0m ? 0m : (candle.ClosePrice - candle.OpenPrice) / candle.OpenPrice * 100m);
		while (_movements.Count > BiasWindowSize)
			_movements.Dequeue();
		if (_movements.Count < 5)
			return;
		var rows = _movements.ToArray();
		var recent = rows.TakeLast(5).Sum();
		var mean = rows.Average();
		var variance = rows.Sum(x => (x - mean) * (x - mean)) / rows.Length;
		var volatility = (decimal)Math.Sqrt((double)variance);
		var run = 0;
		var maxRun = 0;
		for (var i = 1; i < rows.Length; i++)
		{
			run = rows[i - 1] != 0m && Math.Sign(rows[i]) == Math.Sign(rows[i - 1]) ? run + 1 : 0;
			maxRun = Math.Max(maxRun, run);
		}
		var body = candle.HighPrice > candle.LowPrice ? Math.Abs(candle.ClosePrice - candle.OpenPrice) / (candle.HighPrice - candle.LowPrice) : 0m;
		var score = Math.Clamp(Math.Clamp(recent / 2m, -.5m, .5m)
			+ Math.Sign(recent) * Math.Min(.3m, volatility / 10m) + Math.Sign(recent) * Math.Min(.2m, maxRun / 10m)
			+ (candle.ClosePrice > candle.OpenPrice ? 1 : -1) * body * .2m, -1m, 1m);
		TradeSignals(candle.ClosePrice < vwap && score < -BiasThreshold, candle.ClosePrice > vwap && score > BiasThreshold,
			candle.ClosePrice > vwap, candle.ClosePrice < vwap);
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

}
