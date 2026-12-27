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

/// <summary>Enhanced Range Filter Atr Tp Sl strategy.</summary>
public class EnhancedRangeFilterAtrTpSlStrategy : Strategy
{
	private readonly StrategyParam<int> _pRangePeriod;
	private readonly StrategyParam<decimal> _pRangeMultiplier;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<decimal> _pRsiLower;
	private readonly StrategyParam<decimal> _pRsiUpper;
	private readonly StrategyParam<int> _pFastEmaPeriod;
	private readonly StrategyParam<int> _pSlowEmaPeriod;
	private readonly StrategyParam<int> _pVolumePeriod;
	private readonly StrategyParam<int> _pAtrAveragePeriod;
	private readonly StrategyParam<decimal> _pMinimumAtrRatio;
	private readonly StrategyParam<decimal> _pTakeProfitMultiplier;
	private readonly StrategyParam<decimal> _pStopLossMultiplier;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _range;
	private ExponentialMovingAverage _smoothRange;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private RelativeStrengthIndex _rsi;
	private AverageTrueRange _atr;
	private SimpleMovingAverage _atrAverage;
	private SimpleMovingAverage _volume;
	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;
	private decimal _entryPrice;
	private decimal _filledPosition;
	private decimal? _filter;
	private decimal _stopDistance;
	private decimal _takeDistance;
	private decimal _stopPrice;
	private decimal _takePrice;

	/// <summary>Initializes the strategy parameters.</summary>
	public EnhancedRangeFilterAtrTpSlStrategy()
	{
		_pRangePeriod = Param(nameof(RangePeriod), 20).SetGreaterThanZero()
			.SetDisplay("Range Period", "Range Period", "Strategy");
		_pRangeMultiplier = Param(nameof(RangeMultiplier), 2m)
			.SetDisplay("Range Multiplier", "Range Multiplier", "Strategy");
		_pAtrPeriod = Param(nameof(AtrPeriod), 14).SetGreaterThanZero()
			.SetDisplay("Atr Period", "Atr Period", "Strategy");
		_pRsiPeriod = Param(nameof(RsiPeriod), 14).SetGreaterThanZero()
			.SetDisplay("Rsi Period", "Rsi Period", "Strategy");
		_pRsiLower = Param(nameof(RsiLower), 40m)
			.SetDisplay("Rsi Lower", "Rsi Lower", "Strategy");
		_pRsiUpper = Param(nameof(RsiUpper), 60m)
			.SetDisplay("Rsi Upper", "Rsi Upper", "Strategy");
		_pFastEmaPeriod = Param(nameof(FastEmaPeriod), 9).SetGreaterThanZero()
			.SetDisplay("Fast Ema Period", "Fast Ema Period", "Strategy");
		_pSlowEmaPeriod = Param(nameof(SlowEmaPeriod), 21).SetGreaterThanZero()
			.SetDisplay("Slow Ema Period", "Slow Ema Period", "Strategy");
		_pVolumePeriod = Param(nameof(VolumePeriod), 20).SetGreaterThanZero()
			.SetDisplay("Volume Period", "Volume Period", "Strategy");
		_pAtrAveragePeriod = Param(nameof(AtrAveragePeriod), 20).SetGreaterThanZero()
			.SetDisplay("Atr Average Period", "Atr Average Period", "Strategy");
		_pMinimumAtrRatio = Param(nameof(MinimumAtrRatio), 1m)
			.SetDisplay("Minimum Atr Ratio", "Minimum Atr Ratio", "Strategy");
		_pTakeProfitMultiplier = Param(nameof(TakeProfitMultiplier), 3m)
			.SetDisplay("Take Profit Multiplier", "Take Profit Multiplier", "Strategy");
		_pStopLossMultiplier = Param(nameof(StopLossMultiplier), 1.5m)
			.SetDisplay("Stop Loss Multiplier", "Stop Loss Multiplier", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame())
			.SetDisplay("Candle Type", "Candle Type", "Strategy");
		OwnTradeReceived += (_, trade) =>
		{
			var position = Position;
			if (position == 0m)
				_entryPrice = 0m;
			else if (_filledPosition == 0m || Math.Sign(position) != Math.Sign(_filledPosition))
				_entryPrice = trade.Trade.Price;
			else if (Math.Abs(position) > Math.Abs(_filledPosition))
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(position);
			_filledPosition = position;
			if (Position != 0m)
			{
				_stopPrice = _entryPrice - Math.Sign(Position) * _stopDistance;
				_takePrice = _entryPrice + Math.Sign(Position) * _takeDistance;
			}
		};
	}

	/// <summary>Range Period.</summary>
	public int RangePeriod
	{
		get => _pRangePeriod.Value;
		set => _pRangePeriod.Value = value;
	}

	/// <summary>Range Multiplier.</summary>
	public decimal RangeMultiplier
	{
		get => _pRangeMultiplier.Value;
		set => _pRangeMultiplier.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
	}

	/// <summary>Rsi Lower.</summary>
	public decimal RsiLower
	{
		get => _pRsiLower.Value;
		set => _pRsiLower.Value = value;
	}

	/// <summary>Rsi Upper.</summary>
	public decimal RsiUpper
	{
		get => _pRsiUpper.Value;
		set => _pRsiUpper.Value = value;
	}

	/// <summary>Fast Ema Period.</summary>
	public int FastEmaPeriod
	{
		get => _pFastEmaPeriod.Value;
		set => _pFastEmaPeriod.Value = value;
	}

	/// <summary>Slow Ema Period.</summary>
	public int SlowEmaPeriod
	{
		get => _pSlowEmaPeriod.Value;
		set => _pSlowEmaPeriod.Value = value;
	}

	/// <summary>Volume Period.</summary>
	public int VolumePeriod
	{
		get => _pVolumePeriod.Value;
		set => _pVolumePeriod.Value = value;
	}

	/// <summary>Atr Average Period.</summary>
	public int AtrAveragePeriod
	{
		get => _pAtrAveragePeriod.Value;
		set => _pAtrAveragePeriod.Value = value;
	}

	/// <summary>Minimum Atr Ratio.</summary>
	public decimal MinimumAtrRatio
	{
		get => _pMinimumAtrRatio.Value;
		set => _pMinimumAtrRatio.Value = value;
	}

	/// <summary>Take Profit Multiplier.</summary>
	public decimal TakeProfitMultiplier
	{
		get => _pTakeProfitMultiplier.Value;
		set => _pTakeProfitMultiplier.Value = value;
	}

	/// <summary>Stop Loss Multiplier.</summary>
	public decimal StopLossMultiplier
	{
		get => _pStopLossMultiplier.Value;
		set => _pStopLossMultiplier.Value = value;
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
		_bars.Clear();
		_lastTime = default;
		_pendingOrder = null;
		_capacity = 0;
		_entryPrice = 0m;
		_filledPosition = 0m;
		_filter = default;
		_stopDistance = default;
		_takeDistance = default;
		_stopPrice = default;
		_takePrice = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_capacity = Math.Max(8, new[] { RangePeriod, AtrPeriod, RsiPeriod, FastEmaPeriod, SlowEmaPeriod, VolumePeriod, AtrAveragePeriod }.Max() * 3 + 8);
		_range = new ExponentialMovingAverage { Length = RangePeriod };
		_smoothRange = new ExponentialMovingAverage { Length = RangePeriod * 2 - 1 };
		_fast = new ExponentialMovingAverage { Length = FastEmaPeriod };
		_slow = new ExponentialMovingAverage { Length = SlowEmaPeriod };
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
		_atr = new AverageTrueRange { Length = AtrPeriod };
		_atrAverage = new SimpleMovingAverage { Length = AtrAveragePeriod };
		_volume = new SimpleMovingAverage { Length = VolumePeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _fast);
			Plot(area, _slow);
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
		_bars.Add(candle);
		if (_bars.Count > _capacity)
			_bars.RemoveAt(0);
		var fast = CandleValue(_fast, candle);
		var slow = CandleValue(_slow, candle);
		var rsi = CandleValue(_rsi, candle);
		var atr = CandleValue(_atr, candle);
		var atrAverage = _atr.IsFormed ? NumberValue(_atrAverage, atr, candle.OpenTime) : 0m;
		var volume = NumberValue(_volume, candle.TotalVolume, candle.OpenTime);
		if (_bars.Count < 2)
			return;
		var price = candle.ClosePrice;
		var change = Math.Abs(price - _bars[^2].ClosePrice);
		var range = NumberValue(_range, change, candle.OpenTime);
		var smooth = _range.IsFormed ? NumberValue(_smoothRange, range, candle.OpenTime) : 0m;
		if (!_smoothRange.IsFormed)
			return;
		var previous = _filter ?? price;
		_filter = price > previous ? Math.Max(previous, price - RangeMultiplier * smooth) : Math.Min(previous, price + RangeMultiplier * smooth);
		if (!_fast.IsFormed || !_slow.IsFormed || !_rsi.IsFormed || !_atr.IsFormed || !_atrAverage.IsFormed || !_volume.IsFormed || !CanTrade)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? price <= _stopPrice || price >= _takePrice : price >= _stopPrice || price <= _takePrice)
				ApplyTarget(0m);
			return;
		}
		var valid = candle.TotalVolume > volume && rsi >= RsiLower && rsi <= RsiUpper && atr > MinimumAtrRatio * atrAverage;
		var side = valid && _bars[^2].ClosePrice <= previous && price > _filter && fast > slow ? 1
			: valid && _bars[^2].ClosePrice >= previous && price < _filter && fast < slow ? -1 : 0;
		if (side == 0)
			return;
		_stopDistance = atr * StopLossMultiplier;
		_takeDistance = atr * TakeProfitMultiplier;
		ApplyTarget(side * Volume);
	}
}
