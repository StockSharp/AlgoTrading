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

/// <summary>VWAP Hidden Markov Model strategy.</summary>
public class VwapHiddenMarkovModelStrategy : Strategy
{
	private readonly StrategyParam<int> _pHmmDataLength;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<DataType> _pCandleType;
	private decimal _weighted, _volume;
	private readonly List<(decimal price, decimal volume)> _history = [];
	private DateTime _lastTime;
	private IChartLineElement _vwapLine;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public VwapHiddenMarkovModelStrategy()
	{
		_pHmmDataLength = Param(nameof(HmmDataLength), 100)
		.SetGreaterThanZero()
		.SetDisplay("HMM Data Length", "Number of periods to use for HMM", "HMM Settings");
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
		.SetGreaterThanZero()
		.SetDisplay("Stop Loss %", "Stop Loss percentage from entry price", "Risk Management");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Hmm Data Length.</summary>
	public int HmmDataLength
	{
		get => _pHmmDataLength.Value;
		set => _pHmmDataLength.Value = value;
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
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
		_history.Clear();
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
		StartProtection(new Unit(0m, UnitTypes.Absolute), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
		_history.Add((candle.ClosePrice, candle.TotalVolume));
		if (_history.Count > HmmDataLength)
			_history.RemoveAt(0);
		if (_history.Count < HmmDataLength)
			return;
		var state = FilterState();
		TradeSignals(state == 1 && candle.ClosePrice > vwap, state == 2 && candle.ClosePrice < vwap, false, false);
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

	private int FilterState()
	{
		decimal[,] transition = { { .8m, .1m, .1m }, { .2m, .7m, .1m }, { .2m, .1m, .7m } };
		decimal[,] emission = { { .3m, .2m, .3m, .2m }, { .1m, .1m, .3m, .5m }, { .5m, .3m, .1m, .1m } };
		var probabilities = new[] { 1m / 3m, 1m / 3m, 1m / 3m };
		for (var i = 1; i < _history.Count; i++)
		{
			var previous = _history[i - 1];
			var current = _history[i];
			if (previous.price <= 0m)
				continue;
			var observation = (current.price < previous.price ? 0 : 2)
				+ (previous.volume > 0m && current.volume / previous.volume > 1.1m ? 1 : 0);
			var next = new decimal[3];
			for (var to = 0; to < 3; to++)
				for (var from = 0; from < 3; from++)
					next[to] += probabilities[from] * transition[from, to] * emission[to, observation];
			var total = next.Sum();
			probabilities = next.Select(p => p / total).ToArray();
		}
		return Array.IndexOf(probabilities, probabilities.Max());
	}

}
