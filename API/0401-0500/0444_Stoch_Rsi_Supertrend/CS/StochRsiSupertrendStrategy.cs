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
/// <summary>Stoch Rsi Supertrend strategy.</summary>
public class StochRsiSupertrendStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<int> _pEmaLength;
	private readonly StrategyParam<int> _pSupertrendLength;
	private readonly StrategyParam<decimal> _pSupertrendMultiplier;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<int> _pStochLength;
	private readonly StrategyParam<int> _pKLength;
	private readonly StrategyParam<int> _pDLength;
	private readonly StrategyParam<bool> _pIsLongEnabled;
	private readonly StrategyParam<bool> _pIsShortEnabled;
	private ExponentialMovingAverage _ema;
	private SuperTrend _trend;
	private int _cooldown;
	private RelativeStrengthIndex _rsi;
	private readonly Queue<decimal> _rsis = [], _rawK = [], _smoothK = [];
	private decimal? _previousK, _previousD;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public StochRsiSupertrendStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pRsiLength = Param(nameof(RsiLength), 14).SetGreaterThanZero().SetDisplay("RSI Length", "RSI period", "RSI");
		_pEmaLength = Param(nameof(EmaLength), 50).SetGreaterThanZero().SetDisplay("EMA Length", "Trend EMA period", "Moving Average");
		_pSupertrendLength = Param(nameof(SupertrendLength), 11).SetGreaterThanZero().SetDisplay("SuperTrend Length", "SuperTrend ATR period", "SuperTrend");
		_pSupertrendMultiplier = Param(nameof(SupertrendMultiplier), 2.0m).SetDisplay("SuperTrend Multiplier", "SuperTrend ATR multiplier", "SuperTrend");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pStochLength = Param(nameof(StochLength), 14).SetDisplay("Stoch Length", "Stoch Length", "Strategy");
		_pKLength = Param(nameof(KLength), 3).SetDisplay("KLength", "KLength", "Strategy");
		_pDLength = Param(nameof(DLength), 3).SetDisplay("DLength", "DLength", "Strategy");
		_pIsLongEnabled = Param(nameof(IsLongEnabled), true).SetDisplay("Is Long Enabled", "Is Long Enabled", "Strategy");
		_pIsShortEnabled = Param(nameof(IsShortEnabled), false).SetDisplay("Is Short Enabled", "Is Short Enabled", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Rsi Length.</summary>
	public int RsiLength { get => _pRsiLength.Value; set => _pRsiLength.Value = value; }
	/// <summary>Ema Length.</summary>
	public int EmaLength { get => _pEmaLength.Value; set => _pEmaLength.Value = value; }
	/// <summary>Supertrend Length.</summary>
	public int SupertrendLength { get => _pSupertrendLength.Value; set => _pSupertrendLength.Value = value; }
	/// <summary>Supertrend Multiplier.</summary>
	public decimal SupertrendMultiplier { get => _pSupertrendMultiplier.Value; set => _pSupertrendMultiplier.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Stoch Length.</summary>
	public int StochLength { get => _pStochLength.Value; set => _pStochLength.Value = value; }
	/// <summary>KLength.</summary>
	public int KLength { get => _pKLength.Value; set => _pKLength.Value = value; }
	/// <summary>DLength.</summary>
	public int DLength { get => _pDLength.Value; set => _pDLength.Value = value; }
	/// <summary>Is Long Enabled.</summary>
	public bool IsLongEnabled { get => _pIsLongEnabled.Value; set => _pIsLongEnabled.Value = value; }
	/// <summary>Is Short Enabled.</summary>
	public bool IsShortEnabled { get => _pIsShortEnabled.Value; set => _pIsShortEnabled.Value = value; }

	/// <inheritdoc/>
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => Security is null ? [] : [(Security, CandleType)];
	/// <inheritdoc/>
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_ema = null;
		_trend = null;
		_cooldown = 0;
		_rsi = null;
		_rsis.Clear();
		_rawK.Clear();
		_smoothK.Clear();
		_previousK = _previousD = null;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_ema = new ExponentialMovingAverage
		{
			Length = EmaLength
		};
		_trend = new SuperTrend
		{
			Length = SupertrendLength,
			Multiplier = SupertrendMultiplier
		};
		_rsi = new RelativeStrengthIndex
		{
			Length = RsiLength
		};
		if (StochLength < 2 || KLength < 1 || DLength < 1)
			throw new InvalidOperationException("Positive stochastic lengths are required.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _ema);
			Plot(area, _trend);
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

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading() && (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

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
		var ema = CandleValue(_ema, candle);
		var trend = (SuperTrendIndicatorValue)_trend.Process(candle);
		var rsi = CandleValue(_rsi, candle);
		if (!_rsi.IsFormed)
			return;
		_rsis.Enqueue(rsi);
		if (_rsis.Count > StochLength)
			_rsis.Dequeue();
		if (_rsis.Count < StochLength)
			return;
		var low = _rsis.Min();
		var high = _rsis.Max();
		_rawK.Enqueue(high == low ? 50m : 100m * (rsi - low) / (high - low));
		if (_rawK.Count > KLength)
			_rawK.Dequeue();
		if (_rawK.Count < KLength)
			return;
		var k = _rawK.Average();
		_smoothK.Enqueue(k);
		if (_smoothK.Count > DLength)
			_smoothK.Dequeue();
		if (_smoothK.Count < DLength)
			return;
		var d = _smoothK.Average();
		var priorK = _previousK;
		var priorD = _previousD;
		_previousK = k;
		_previousD = d;
		if (!_ema.IsFormed || !_trend.IsFormed || trend.IsEmpty || priorK is not decimal pk || priorD is not decimal pd)
			return;
		var up = k > d && pk <= pd;
		var down = k < d && pk >= pd;
		TradeSignals(IsLongEnabled && candle.ClosePrice > ema && trend.IsUpTrend && k < 20m && up, IsShortEnabled && candle.ClosePrice < ema && !trend.IsUpTrend && k > 80m && down, k > 80m && down, k < 20m && up);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position > 0m && closeLong || Position < 0m && closeShort)
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
			return;
		}

		var direction = buy ? 1 : sell ? -1 : 0;
		if (!cooling && direction != 0 && Position == 0m)
		{
			ApplyTarget(direction * Volume);
			_cooldown = CooldownBars;
			return;
		}
	}
}
