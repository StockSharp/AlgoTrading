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

/// <summary>VWAP Stochastic Divergence strategy.</summary>
public class VwapAdxTrendStrategy : Strategy
{
	private readonly StrategyParam<int> _pAdxPeriod;
	private readonly StrategyParam<decimal> _pAdxThreshold;
	private readonly StrategyParam<decimal> _pAdxExitThreshold;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pSignalCooldownBars;
	private readonly StrategyParam<int> _pStochPeriod;
	private readonly StrategyParam<int> _pKPeriod;
	private readonly StrategyParam<int> _pDPeriod;
	private readonly StrategyParam<int> _pDivergenceLookback;
	private int _cooldown;
	private decimal _weighted, _volume;
	private StochasticK _rawK;
	private SimpleMovingAverage _k, _d;
	private AverageDirectionalIndex _adx;
	private DateTime _lastTime;
	private IChartLineElement _vwapLine;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public VwapAdxTrendStrategy()
	{
		_pAdxPeriod = Param(nameof(AdxPeriod), 14)
		.SetDisplay("ADX Period", "Period for ADX and Directional Index calculations", "ADX")

		.SetOptimize(8, 20, 2);
		_pAdxThreshold = Param(nameof(AdxThreshold), 25m)
		.SetDisplay("ADX Threshold", "ADX threshold for trend strength entry", "ADX")

		.SetOptimize(20m, 40m, 5m);
		_pAdxExitThreshold = Param(nameof(AdxExitThreshold), 20m)
		.SetDisplay("ADX Exit Threshold", "ADX threshold for trend strength exit", "ADX")

		.SetOptimize(10m, 25m, 5m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
		.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSignalCooldownBars = Param(nameof(SignalCooldownBars), 4)
		.SetNotNegative()
		.SetDisplay("Signal Cooldown Bars", "Closed candles to wait before a new DI crossover entry", "General");
		_pStochPeriod = Param(nameof(StochPeriod), 14).SetGreaterThanZero();
		_pKPeriod = Param(nameof(KPeriod), 3).SetGreaterThanZero();
		_pDPeriod = Param(nameof(DPeriod), 3).SetGreaterThanZero();
		_pDivergenceLookback = Param(nameof(DivergenceLookback), 5).SetGreaterThanZero();
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Adx Period.</summary>
	public int AdxPeriod
	{
		get => _pAdxPeriod.Value;
		set => _pAdxPeriod.Value = value;
	}

	/// <summary>Adx Threshold.</summary>
	public decimal AdxThreshold
	{
		get => _pAdxThreshold.Value;
		set => _pAdxThreshold.Value = value;
	}

	/// <summary>Adx Exit Threshold.</summary>
	public decimal AdxExitThreshold
	{
		get => _pAdxExitThreshold.Value;
		set => _pAdxExitThreshold.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Signal Cooldown Bars.</summary>
	public int SignalCooldownBars
	{
		get => _pSignalCooldownBars.Value;
		set => _pSignalCooldownBars.Value = value;
	}

	/// <summary>Stoch Period.</summary>
	public int StochPeriod
	{
		get => _pStochPeriod.Value;
		set => _pStochPeriod.Value = value;
	}

	/// <summary>KPeriod.</summary>
	public int KPeriod
	{
		get => _pKPeriod.Value;
		set => _pKPeriod.Value = value;
	}

	/// <summary>DPeriod.</summary>
	public int DPeriod
	{
		get => _pDPeriod.Value;
		set => _pDPeriod.Value = value;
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
		_vwapLine = null;
		_lastTime = default;
		_pendingOrder = null;
		_cooldown = 0;
		_weighted = _volume = 0m;
		_pivots.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_rawK = new StochasticK { Length = StochPeriod };
		_k = new SimpleMovingAverage { Length = KPeriod };
		_d = new SimpleMovingAverage { Length = DPeriod };
		_adx = new AverageDirectionalIndex { Length = AdxPeriod };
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
			_vwapLine = area.Chart.CreateLineElement();
			_vwapLine.FullTitle = "VWAP";
			area.Chart.AddElement(area, _vwapLine);
			Plot(CreateChartArea(), _rawK);
			Plot(CreateChartArea(), _adx);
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
		var adx = (AverageDirectionalIndexValue)_adx.Process(candle);
		var rawK = CandleValue(_rawK, candle);
		if (!_rawK.IsFormed)
			return;
		var k = NumberValue(_k, rawK, candle.OpenTime);
		if (!_k.IsFormed)
			return;
		var d = NumberValue(_d, k, candle.OpenTime);
		var divergence = Divergence();
		var ready = _pivots.Count >= DivergenceLookback * 2;
		_pivots.Add((candle.HighPrice, candle.LowPrice, k));
		if (_pivots.Count > DivergenceLookback * 2)
			_pivots.RemoveAt(0);
		if (!ready || !_d.IsFormed || !_adx.IsFormed || adx.MovingAverage is not decimal strength)
			return;
		TradeSignals(strength >= AdxThreshold && divergence > 0 && candle.ClosePrice < vwap,
			strength >= AdxThreshold && divergence < 0 && candle.ClosePrice > vwap,
			candle.ClosePrice >= vwap || strength < AdxExitThreshold || k >= 80m,
			candle.ClosePrice <= vwap || strength < AdxExitThreshold || k <= 20m);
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
			_cooldown = SignalCooldownBars;
			return;
		}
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
