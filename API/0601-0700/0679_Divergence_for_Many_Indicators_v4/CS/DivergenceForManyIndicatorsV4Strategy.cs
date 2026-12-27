namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Divergence for Many Indicators v4 trading rules.</summary>
public class DivergenceForManyIndicatorsV4Strategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _pivotLeft;
	private readonly StrategyParam<int> _pivotRight;
	private readonly StrategyParam<int> _minDivergence;
	private readonly StrategyParam<int> _rsiPeriod;
	private readonly StrategyParam<int> _macdFastPeriod;
	private readonly StrategyParam<int> _macdSlowPeriod;
	private readonly StrategyParam<int> _macdSignalPeriod;
	private readonly StrategyParam<int> _stochasticPeriod;
	private readonly StrategyParam<int> _cciPeriod;
	private readonly StrategyParam<int> _momentumPeriod;
	private readonly StrategyParam<int> _mfiPeriod;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousClose;
	private decimal? _previousTypical;
	private decimal _obv;

	/// <summary>Initializes the strategy parameters.</summary>
	public DivergenceForManyIndicatorsV4Strategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_pivotLeft = Param<int>(nameof(PivotLeft), 5).SetDisplay(nameof(PivotLeft), "PivotLeft calculation length.", "Parameters");
		_pivotRight = Param<int>(nameof(PivotRight), 5).SetDisplay(nameof(PivotRight), "PivotRight calculation length.", "Parameters");
		_minDivergence = Param<int>(nameof(MinDivergence), 2).SetDisplay(nameof(MinDivergence), "MinDivergence calculation length.", "Parameters");
		_rsiPeriod = Param<int>(nameof(RsiPeriod), 14).SetDisplay(nameof(RsiPeriod), "RsiPeriod calculation length.", "Parameters");
		_macdFastPeriod = Param<int>(nameof(MacdFastPeriod), 12).SetDisplay(nameof(MacdFastPeriod), "MacdFastPeriod calculation length.", "Parameters");
		_macdSlowPeriod = Param<int>(nameof(MacdSlowPeriod), 26).SetDisplay(nameof(MacdSlowPeriod), "MacdSlowPeriod calculation length.", "Parameters");
		_macdSignalPeriod = Param<int>(nameof(MacdSignalPeriod), 9).SetDisplay(nameof(MacdSignalPeriod), "MacdSignalPeriod calculation length.", "Parameters");
		_stochasticPeriod = Param<int>(nameof(StochasticPeriod), 14).SetDisplay(nameof(StochasticPeriod), "StochasticPeriod calculation length.", "Parameters");
		_cciPeriod = Param<int>(nameof(CciPeriod), 20).SetDisplay(nameof(CciPeriod), "CciPeriod calculation length.", "Parameters");
		_momentumPeriod = Param<int>(nameof(MomentumPeriod), 10).SetDisplay(nameof(MomentumPeriod), "MomentumPeriod calculation length.", "Parameters");
		_mfiPeriod = Param<int>(nameof(MfiPeriod), 14).SetDisplay(nameof(MfiPeriod), "MfiPeriod calculation length.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 4m).SetDisplay(nameof(TakeProfitPercent), "TakeProfitPercent threshold.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 2m).SetDisplay(nameof(StopLossPercent), "StopLossPercent threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>PivotLeft calculation length.</summary>
	public int PivotLeft
	{
		get => _pivotLeft.Value;
		set => _pivotLeft.Value = value;
	}

	/// <summary>PivotRight calculation length.</summary>
	public int PivotRight
	{
		get => _pivotRight.Value;
		set => _pivotRight.Value = value;
	}

	/// <summary>MinDivergence calculation length.</summary>
	public int MinDivergence
	{
		get => _minDivergence.Value;
		set => _minDivergence.Value = value;
	}

	/// <summary>RsiPeriod calculation length.</summary>
	public int RsiPeriod
	{
		get => _rsiPeriod.Value;
		set => _rsiPeriod.Value = value;
	}

	/// <summary>MacdFastPeriod calculation length.</summary>
	public int MacdFastPeriod
	{
		get => _macdFastPeriod.Value;
		set => _macdFastPeriod.Value = value;
	}

	/// <summary>MacdSlowPeriod calculation length.</summary>
	public int MacdSlowPeriod
	{
		get => _macdSlowPeriod.Value;
		set => _macdSlowPeriod.Value = value;
	}

	/// <summary>MacdSignalPeriod calculation length.</summary>
	public int MacdSignalPeriod
	{
		get => _macdSignalPeriod.Value;
		set => _macdSignalPeriod.Value = value;
	}

	/// <summary>StochasticPeriod calculation length.</summary>
	public int StochasticPeriod
	{
		get => _stochasticPeriod.Value;
		set => _stochasticPeriod.Value = value;
	}

	/// <summary>CciPeriod calculation length.</summary>
	public int CciPeriod
	{
		get => _cciPeriod.Value;
		set => _cciPeriod.Value = value;
	}

	/// <summary>MomentumPeriod calculation length.</summary>
	public int MomentumPeriod
	{
		get => _momentumPeriod.Value;
		set => _momentumPeriod.Value = value;
	}

	/// <summary>MfiPeriod calculation length.</summary>
	public int MfiPeriod
	{
		get => _mfiPeriod.Value;
		set => _mfiPeriod.Value = value;
	}

	/// <summary>TakeProfitPercent threshold.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
	}

	/// <summary>StopLossPercent threshold.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousClose = _previousTypical = null; _obv = 0m;
		_indicators.Clear();
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
		_pivots.Clear(); _lastLow = _lastHigh = null; _pivotIndex = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || RsiPeriod < 1 || MacdFastPeriod < 1 || MacdSlowPeriod <= MacdFastPeriod || MacdSignalPeriod < 1 || PivotLeft < 1 || PivotRight < 1 || MinDivergence < 1 || MinDivergence > 7 || StochasticPeriod < 1 || CciPeriod < 1 || MomentumPeriod < 1 || MfiPeriod < 1 || TakeProfitPercent <= 0m || StopLossPercent <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var fast = Ema("macdFast", MacdFastPeriod, candle.ClosePrice, candle.OpenTime); var slow = Ema("macdSlow", MacdSlowPeriod, candle.ClosePrice, candle.OpenTime);
		var signalMa = fast is not null && slow is not null ? Ema("macdSignal", MacdSignalPeriod, fast.Value - slow.Value, candle.OpenTime) : null;
		var rsi = Rsi("rsi", RsiPeriod, candle.ClosePrice, candle.OpenTime);
		var highs = Window("high", candle.HighPrice, StochasticPeriod); var lows = Window("low", candle.LowPrice, StochasticPeriod); var momentum = Window("momentum", candle.ClosePrice, MomentumPeriod + 1);
		var cci = ReadCandle(Indicator("cci", () => new CommodityChannelIndex { Length = CciPeriod }), candle);
		var typical = (candle.HighPrice + candle.LowPrice + candle.ClosePrice) / 3m;
		var positive = Window("positiveMoney", _previousTypical < typical ? typical * candle.TotalVolume : 0m, MfiPeriod); var negative = Window("negativeMoney", _previousTypical > typical ? typical * candle.TotalVolume : 0m, MfiPeriod);
		if (_previousClose is decimal previous) _obv += Math.Sign(candle.ClosePrice - previous) * candle.TotalVolume;
		_previousClose = candle.ClosePrice; _previousTypical = typical;
		if (signalMa is null || rsi is null || cci is null || highs.Count < StochasticPeriod || momentum.Count < MomentumPeriod + 1 || positive.Count < MfiPeriod) return;
		var range = highs.Max() - lows.Min(); var stoch = range == 0m ? 50m : 100m * (candle.ClosePrice - lows.Min()) / range;
		var money = positive.Sum() + negative.Sum(); var mfi = money == 0m ? 50m : 100m * positive.Sum() / money;
		var direction = Divergence(candle, [rsi.Value, fast.Value - slow.Value - signalMa.Value, stoch, cci.Value, candle.ClosePrice - momentum[0], _obv, mfi], PivotLeft, PivotRight, 1, int.MaxValue, MinDivergence, false);
		if (!CanTrade()) return;
		if (Risk(candle.ClosePrice, _entryPrice * StopLossPercent / 100m, _entryPrice * TakeProfitPercent / 100m, 0m)) MoveTo(0m);
		else if (direction > 0 && Position <= 0m) MoveTo(Volume);
		else if (direction < 0 && Position >= 0m) MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>(null) : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (!_indicators.TryGetValue(key, out var indicator)) _indicators.Add(key, indicator = create());
		return indicator;
	}

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private decimal? Rsi(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new RelativeStrengthIndex { Length = length }), value, time);

	private static decimal? ReadCandle(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(new CandleIndicatorValue(indicator, candle));
		return indicator.IsFormed && !value.IsEmpty ? value.GetValue<decimal>() : null;
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

	private decimal _entryPrice;
	private decimal _filledPosition;
	private decimal _bestPrice;

	private void TrackFill(Subscription subscription, MyTrade trade)
	{
		var current = Position;
		if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition)) _entryPrice = trade.Trade.Price;
		else if (Math.Abs(current) > Math.Abs(_filledPosition)) _entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
		if (current != 0m && (Math.Sign(current) != Math.Sign(_filledPosition) || Math.Abs(current) > Math.Abs(_filledPosition))) _bestPrice = _entryPrice;
		_filledPosition = current;
	}

	private bool Risk(decimal price, decimal stopDistance, decimal profitDistance, decimal trailingDistance)
	{
		if (Position == 0m) return false;
		var direction = Math.Sign(Position);
		_bestPrice = direction > 0 ? Math.Max(_bestPrice, price) : Math.Min(_bestPrice, price);
		return stopDistance > 0m && (price - _entryPrice) * direction <= -stopDistance
			|| profitDistance > 0m && (price - _entryPrice) * direction >= profitDistance
			|| trailingDistance > 0m && (_bestPrice - price) * direction >= trailingDistance;
	}

	private readonly List<(ICandleMessage candle, decimal[] values, int index)> _pivots = [];
	private (ICandleMessage candle, decimal[] values, int index)? _lastLow;
	private (ICandleMessage candle, decimal[] values, int index)? _lastHigh;
	private int _pivotIndex;

	private int Divergence(ICandleMessage candle, decimal[] values, int left, int right, int minRange, int maxRange, int confirmations, bool hidden)
	{
		_pivots.Add((candle, values, _pivotIndex++)); if (_pivots.Count > left + right + 1) _pivots.RemoveAt(0);
		if (_pivots.Count < left + right + 1) return 0;
		var p = _pivots[left]; var signal = 0;
		if (_pivots.Where((_, i) => i != left).All(b => b.candle.LowPrice > p.candle.LowPrice))
		{
			if (_lastLow is { } previous && p.index - previous.index >= minRange && p.index - previous.index <= maxRange)
			{
				var count = p.values.Where((v, i) => p.candle.LowPrice < previous.candle.LowPrice && v > previous.values[i] || hidden && p.candle.LowPrice > previous.candle.LowPrice && v < previous.values[i]).Count();
				if (count >= confirmations) signal = 1;
			}
			_lastLow = p;
		}
		if (_pivots.Where((_, i) => i != left).All(b => b.candle.HighPrice < p.candle.HighPrice))
		{
			if (_lastHigh is { } previous && p.index - previous.index >= minRange && p.index - previous.index <= maxRange)
			{
				var count = p.values.Where((v, i) => p.candle.HighPrice > previous.candle.HighPrice && v < previous.values[i] || hidden && p.candle.HighPrice < previous.candle.HighPrice && v > previous.values[i]).Count();
				if (count >= confirmations && signal == 0) signal = -1;
			}
			_lastHigh = p;
		}
		return signal;
	}

}
