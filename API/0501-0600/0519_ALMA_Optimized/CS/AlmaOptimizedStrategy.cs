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

/// <summary>ALMA Optimized strategy.</summary>
public class AlmaOptimizedStrategy : Strategy
{
	private readonly StrategyParam<int> _pAlmaLength;
	private readonly StrategyParam<int> _pEmaLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pFastEmaLength;
	private readonly StrategyParam<int> _pAtrLength;
	private readonly StrategyParam<int> _pAdxLength;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<int> _pBbLength;
	private readonly StrategyParam<decimal> _pBbMultiplier;
	private readonly StrategyParam<decimal> _pMinimumAtr;
	private readonly StrategyParam<decimal> _pAdxLevel;
	private readonly StrategyParam<decimal> _pStopAtrMultiplier;
	private readonly StrategyParam<decimal> _pTakeAtrMultiplier;
	private readonly StrategyParam<int> _pExitBars;
	private decimal? _previousDifference;
	private decimal _entryAtr;
	private readonly Queue<decimal> _almaPrices = new();
	private ExponentialMovingAverage _ema;
	private ExponentialMovingAverage _fast;
	private AverageTrueRange _atr;
	private AverageDirectionalIndex _adx;
	private RelativeStrengthIndex _rsi;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AlmaOptimizedStrategy()
	{
		_pAlmaLength = Param(nameof(AlmaLength), 9).SetDisplay("ALMA Length", "ALMA period", "Indicator");
		_pEmaLength = Param(nameof(EmaLength), 72).SetDisplay("EMA Length", "Slow EMA period", "Indicator");
		_pCooldownBars = Param(nameof(CooldownBars), 7).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Trading");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pFastEmaLength = Param(nameof(FastEmaLength), 20).SetDisplay("Fast Ema Length", "Fast Ema Length", "Strategy");
		_pAtrLength = Param(nameof(AtrLength), 14).SetDisplay("Atr Length", "Atr Length", "Strategy");
		_pAdxLength = Param(nameof(AdxLength), 10).SetDisplay("Adx Length", "Adx Length", "Strategy");
		_pRsiLength = Param(nameof(RsiLength), 14).SetDisplay("Rsi Length", "Rsi Length", "Strategy");
		_pBbLength = Param(nameof(BbLength), 20).SetDisplay("Bb Length", "Bb Length", "Strategy");
		_pBbMultiplier = Param(nameof(BbMultiplier), 3m).SetDisplay("Bb Multiplier", "Bb Multiplier", "Strategy");
		_pMinimumAtr = Param(nameof(MinimumAtr), 0.005m).SetDisplay("Minimum Atr", "Minimum Atr", "Strategy");
		_pAdxLevel = Param(nameof(AdxLevel), 30m).SetDisplay("Adx Level", "Adx Level", "Strategy");
		_pStopAtrMultiplier = Param(nameof(StopAtrMultiplier), 5m).SetDisplay("Stop Atr Multiplier", "Stop Atr Multiplier", "Strategy");
		_pTakeAtrMultiplier = Param(nameof(TakeAtrMultiplier), 4m).SetDisplay("Take Atr Multiplier", "Take Atr Multiplier", "Strategy");
		_pExitBars = Param(nameof(ExitBars), 0).SetDisplay("Exit Bars", "Exit Bars", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
	}

	/// <summary>Alma Length.</summary>
	public int AlmaLength
	{
		get => _pAlmaLength.Value;
		set => _pAlmaLength.Value = value;
	}

	/// <summary>Ema Length.</summary>
	public int EmaLength
	{
		get => _pEmaLength.Value;
		set => _pEmaLength.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Fast Ema Length.</summary>
	public int FastEmaLength
	{
		get => _pFastEmaLength.Value;
		set => _pFastEmaLength.Value = value;
	}

	/// <summary>Atr Length.</summary>
	public int AtrLength
	{
		get => _pAtrLength.Value;
		set => _pAtrLength.Value = value;
	}

	/// <summary>Adx Length.</summary>
	public int AdxLength
	{
		get => _pAdxLength.Value;
		set => _pAdxLength.Value = value;
	}

	/// <summary>Rsi Length.</summary>
	public int RsiLength
	{
		get => _pRsiLength.Value;
		set => _pRsiLength.Value = value;
	}

	/// <summary>Bb Length.</summary>
	public int BbLength
	{
		get => _pBbLength.Value;
		set => _pBbLength.Value = value;
	}

	/// <summary>Bb Multiplier.</summary>
	public decimal BbMultiplier
	{
		get => _pBbMultiplier.Value;
		set => _pBbMultiplier.Value = value;
	}

	/// <summary>Minimum Atr.</summary>
	public decimal MinimumAtr
	{
		get => _pMinimumAtr.Value;
		set => _pMinimumAtr.Value = value;
	}

	/// <summary>Adx Level.</summary>
	public decimal AdxLevel
	{
		get => _pAdxLevel.Value;
		set => _pAdxLevel.Value = value;
	}

	/// <summary>Stop Atr Multiplier.</summary>
	public decimal StopAtrMultiplier
	{
		get => _pStopAtrMultiplier.Value;
		set => _pStopAtrMultiplier.Value = value;
	}

	/// <summary>Take Atr Multiplier.</summary>
	public decimal TakeAtrMultiplier
	{
		get => _pTakeAtrMultiplier.Value;
		set => _pTakeAtrMultiplier.Value = value;
	}

	/// <summary>Exit Bars.</summary>
	public int ExitBars
	{
		get => _pExitBars.Value;
		set => _pExitBars.Value = value;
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
		_almaPrices.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_almaPrices.Clear();
		_ema = new ExponentialMovingAverage { Length = EmaLength };
		_fast = new ExponentialMovingAverage { Length = FastEmaLength };
		_atr = new AverageTrueRange { Length = AtrLength };
		_adx = new AverageDirectionalIndex { Length = AdxLength };
		_rsi = new RelativeStrengthIndex { Length = RsiLength };
		_mean = new SimpleMovingAverage { Length = BbLength };
		_deviation = new StandardDeviation { Length = BbLength };

		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _ema);
			Plot(area, _fast);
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

	private decimal CalculateAlma(decimal price)
	{
		_almaPrices.Enqueue(price);
		if (_almaPrices.Count > AlmaLength)
			_almaPrices.Dequeue();
		if (_almaPrices.Count < AlmaLength)
			return 0m;
		var center = .65d * (AlmaLength - 1);
		var width = AlmaLength / 6d;
		var weights = Enumerable.Range(0, AlmaLength).Select(index => (decimal)Math.Exp(-Math.Pow(index - center, 2) / (2 * width * width))).ToArray();
		return _almaPrices.Select((value, index) => value * weights[index]).Sum() / weights.Sum();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_barIndex++;
		var alma = CalculateAlma(candle.ClosePrice);
		var ema = CandleValue(_ema, candle);
		var fast = CandleValue(_fast, candle);
		var atr = CandleValue(_atr, candle);
		var adx = ((IAverageDirectionalIndexValue)_adx.Process(candle)).MovingAverage ?? 0m;
		var rsi = CandleValue(_rsi, candle);
		var mean = CandleValue(_mean, candle);
		var deviation = CandleValue(_deviation, candle);
		var previous = _previousDifference;
		_previousDifference = _fast.IsFormed ? candle.ClosePrice - fast : null;
		if (_almaPrices.Count < AlmaLength || !_ema.IsFormed || !_fast.IsFormed || !_atr.IsFormed || !_adx.IsFormed || !_rsi.IsFormed || !_mean.IsFormed || !_deviation.IsFormed)
			return;
		if (previous is null)
			return;
		var liquid = atr / candle.ClosePrice > MinimumAtr;
		var isBuy = liquid && candle.ClosePrice > ema && candle.ClosePrice > alma && rsi > 30m && adx > AdxLevel && candle.ClosePrice < mean + deviation * BbMultiplier;
		var isSell = liquid && previous >= 0m && candle.ClosePrice < fast;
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
		if (Position > 0m && (candle.ClosePrice <= _entryPrice - _entryAtr * StopAtrMultiplier || candle.ClosePrice >= _entryPrice + _entryAtr * TakeAtrMultiplier || ExitBars > 0 && _barIndex - _entryIndex >= ExitBars || expired || isSell))
			target = 0m;
		if (Position < 0m && (candle.ClosePrice >= _entryPrice + _entryAtr * StopAtrMultiplier || candle.ClosePrice <= _entryPrice - _entryAtr * TakeAtrMultiplier || ExitBars > 0 && _barIndex - _entryIndex >= ExitBars || expired || isBuy))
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
