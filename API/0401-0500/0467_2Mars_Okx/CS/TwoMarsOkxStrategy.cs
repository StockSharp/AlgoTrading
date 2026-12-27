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

/// <summary>2Mars Okx strategy.</summary>
public class TwoMarsOkxStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBasisLength;
	private readonly StrategyParam<int> _pSignalLength;
	private readonly StrategyParam<int> _pSupertrendPeriod;
	private readonly StrategyParam<decimal> _pSupertrendMultiplier;
	private readonly StrategyParam<int> _pBbLength;
	private readonly StrategyParam<decimal> _pBbWidth;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<int> _pAtrLength;
	private readonly StrategyParam<decimal> _pStopAtrMultiplier;
	private decimal? _previousDifference;
	private decimal _entryAtr;
	private ExponentialMovingAverage _basis;
	private ExponentialMovingAverage _signal;
	private SuperTrend _trend;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private AverageTrueRange _atr;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public TwoMarsOkxStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pBasisLength = Param(nameof(BasisLength), 30).SetGreaterThanZero()
			.SetDisplay("Basis MA Length", "Basis EMA period", "MA");
		_pSignalLength = Param(nameof(SignalLength), 20).SetGreaterThanZero()
			.SetDisplay("Signal MA Length", "Signal EMA period", "MA");
		_pSupertrendPeriod = Param(nameof(SupertrendPeriod), 20).SetGreaterThanZero()
			.SetDisplay("SuperTrend Period", "SuperTrend ATR period", "Trend");
		_pSupertrendMultiplier = Param(nameof(SupertrendMultiplier), 4m).SetDisplay("SuperTrend Multiplier", "SuperTrend ATR multiplier", "Trend");
		_pBbLength = Param(nameof(BbLength), 30).SetGreaterThanZero()
			.SetDisplay("BB Length", "Bollinger Bands period", "BB");
		_pBbWidth = Param(nameof(BbWidth), 3m).SetDisplay("BB Width", "Bollinger Bands width", "BB");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		_pAtrLength = Param(nameof(AtrLength), 14).SetDisplay("Atr Length", "Atr Length", "Strategy");
		_pStopAtrMultiplier = Param(nameof(StopAtrMultiplier), 1.5m).SetDisplay("Stop Atr Multiplier", "Stop Atr Multiplier", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Basis Length.</summary>
	public int BasisLength
	{
		get => _pBasisLength.Value;
		set => _pBasisLength.Value = value;
	}

	/// <summary>Signal Length.</summary>
	public int SignalLength
	{
		get => _pSignalLength.Value;
		set => _pSignalLength.Value = value;
	}

	/// <summary>Supertrend Period.</summary>
	public int SupertrendPeriod
	{
		get => _pSupertrendPeriod.Value;
		set => _pSupertrendPeriod.Value = value;
	}

	/// <summary>Supertrend Multiplier.</summary>
	public decimal SupertrendMultiplier
	{
		get => _pSupertrendMultiplier.Value;
		set => _pSupertrendMultiplier.Value = value;
	}

	/// <summary>Bb Length.</summary>
	public int BbLength
	{
		get => _pBbLength.Value;
		set => _pBbLength.Value = value;
	}

	/// <summary>Bb Width.</summary>
	public decimal BbWidth
	{
		get => _pBbWidth.Value;
		set => _pBbWidth.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Atr Length.</summary>
	public int AtrLength
	{
		get => _pAtrLength.Value;
		set => _pAtrLength.Value = value;
	}

	/// <summary>Stop Atr Multiplier.</summary>
	public decimal StopAtrMultiplier
	{
		get => _pStopAtrMultiplier.Value;
		set => _pStopAtrMultiplier.Value = value;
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
		_fillPosition = _entryPrice = 0m;
		_lastTime = default;
		_pendingOrder = null;
		_cooldown = 0;
		_barIndex = -1;
		_entryIndex = -1;
		_peak = 0m;
		_previousDifference = null;
		_entryAtr = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_basis = new ExponentialMovingAverage { Length = BasisLength };
		_signal = new ExponentialMovingAverage { Length = SignalLength };
		_trend = new SuperTrend { Length = SupertrendPeriod, Multiplier = SupertrendMultiplier };
		_mean = new SimpleMovingAverage { Length = BbLength };
		_deviation = new StandardDeviation { Length = BbLength };
		_atr = new AverageTrueRange { Length = AtrLength };

		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _basis);
			Plot(area, _signal);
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

	private void RecordFill(MyTrade fill)
	{
		var change = fill.Order.Side == Sides.Buy ? fill.Trade.Volume : -fill.Trade.Volume;
		if (_fillPosition == 0m || Math.Sign(_fillPosition) == Math.Sign(change))
			_entryPrice = (_entryPrice * Math.Abs(_fillPosition) + fill.Trade.Price * Math.Abs(change)) / (Math.Abs(_fillPosition) + Math.Abs(change));
		else if (Math.Abs(change) > Math.Abs(_fillPosition))
			_entryPrice = fill.Trade.Price;
		_fillPosition += change;
		if (_fillPosition == 0m)
			_entryPrice = 0m;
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
		_barIndex++;
		var basis = CandleValue(_basis, candle);
		var signal = CandleValue(_signal, candle);
		var trend = CandleValue(_trend, candle);
		var mean = CandleValue(_mean, candle);
		var deviation = CandleValue(_deviation, candle);
		var atr = CandleValue(_atr, candle);

		if (!_basis.IsFormed || !_signal.IsFormed || !_trend.IsFormed || !_mean.IsFormed || !_deviation.IsFormed || !_atr.IsFormed)
			return;
		var previous = _previousDifference;
		_previousDifference = signal - basis;
		if (previous is null)
			return;
		var isBuy = previous <= 0m && signal > basis && candle.ClosePrice > trend;
		var isSell = previous >= 0m && signal < basis && candle.ClosePrice < trend;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		else if (Position < 0m)
			_peak = Math.Min(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (candle.HighPrice >= mean + deviation * BbWidth || candle.ClosePrice <= _entryPrice - _entryAtr * StopAtrMultiplier || expired || isSell))
			target = 0m;
		if (Position < 0m && (candle.LowPrice <= mean - deviation * BbWidth || candle.ClosePrice >= _entryPrice + _entryAtr * StopAtrMultiplier || expired || isBuy))
			target = 0m;
		if (canEnter)
		{
			if (isBuy && Position <= 0m)
				target = Volume;
			else if (isSell && Position >= 0m)
				target = -Volume;
		}
		if (target is decimal next && next != Position)
		{
			ApplyTarget(next);
			if (next != 0m)
			{
				_entryIndex = _barIndex;
				_peak = candle.ClosePrice;
				_entryAtr = atr;
			}
			_cooldown = CooldownBars;
		}
	}

}
