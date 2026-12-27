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

/// <summary>Enhanced Market Structure strategy.</summary>
public class EnhancedMarketStructureStrategy : Strategy
{
	private readonly StrategyParam<int> _pSwingLength;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<int> _pFastEmaPeriod;
	private readonly StrategyParam<int> _pSlowEmaPeriod;
	private readonly StrategyParam<int> _pMacdFast;
	private readonly StrategyParam<int> _pMacdSlow;
	private readonly StrategyParam<int> _pMacdSignal;
	private readonly StrategyParam<int> _pVolumePeriod;
	private readonly StrategyParam<decimal> _pMinimumAtrRatio;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private RelativeStrengthIndex _rsi;
	private AverageTrueRange _atr;
	private ExponentialMovingAverage _macdFast;
	private ExponentialMovingAverage _macdSlow;
	private ExponentialMovingAverage _macdSignal;
	private SimpleMovingAverage _volume;
	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;

	/// <summary>Initializes the strategy parameters.</summary>
	public EnhancedMarketStructureStrategy()
	{
		_pSwingLength = Param(nameof(SwingLength), 10).SetGreaterThanZero()
			.SetDisplay("Swing Length", "Swing Length", "Strategy");
		_pAtrPeriod = Param(nameof(AtrPeriod), 14).SetGreaterThanZero()
			.SetDisplay("Atr Period", "Atr Period", "Strategy");
		_pRsiPeriod = Param(nameof(RsiPeriod), 14).SetGreaterThanZero()
			.SetDisplay("Rsi Period", "Rsi Period", "Strategy");
		_pFastEmaPeriod = Param(nameof(FastEmaPeriod), 12).SetGreaterThanZero()
			.SetDisplay("Fast Ema Period", "Fast Ema Period", "Strategy");
		_pSlowEmaPeriod = Param(nameof(SlowEmaPeriod), 26).SetGreaterThanZero()
			.SetDisplay("Slow Ema Period", "Slow Ema Period", "Strategy");
		_pMacdFast = Param(nameof(MacdFast), 12).SetGreaterThanZero()
			.SetDisplay("Macd Fast", "Macd Fast", "Strategy");
		_pMacdSlow = Param(nameof(MacdSlow), 26).SetGreaterThanZero()
			.SetDisplay("Macd Slow", "Macd Slow", "Strategy");
		_pMacdSignal = Param(nameof(MacdSignal), 9).SetGreaterThanZero()
			.SetDisplay("Macd Signal", "Macd Signal", "Strategy");
		_pVolumePeriod = Param(nameof(VolumePeriod), 20).SetGreaterThanZero()
			.SetDisplay("Volume Period", "Volume Period", "Strategy");
		_pMinimumAtrRatio = Param(nameof(MinimumAtrRatio), 0.5m)
			.SetDisplay("Minimum Atr Ratio", "Minimum Atr Ratio", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromHours(1).TimeFrame())
			.SetDisplay("Candle Type", "Candle Type", "Strategy");
	}

	/// <summary>Swing Length.</summary>
	public int SwingLength
	{
		get => _pSwingLength.Value;
		set => _pSwingLength.Value = value;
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

	/// <summary>Macd Fast.</summary>
	public int MacdFast
	{
		get => _pMacdFast.Value;
		set => _pMacdFast.Value = value;
	}

	/// <summary>Macd Slow.</summary>
	public int MacdSlow
	{
		get => _pMacdSlow.Value;
		set => _pMacdSlow.Value = value;
	}

	/// <summary>Macd Signal.</summary>
	public int MacdSignal
	{
		get => _pMacdSignal.Value;
		set => _pMacdSignal.Value = value;
	}

	/// <summary>Volume Period.</summary>
	public int VolumePeriod
	{
		get => _pVolumePeriod.Value;
		set => _pVolumePeriod.Value = value;
	}

	/// <summary>Minimum Atr Ratio.</summary>
	public decimal MinimumAtrRatio
	{
		get => _pMinimumAtrRatio.Value;
		set => _pMinimumAtrRatio.Value = value;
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
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_capacity = Math.Max(8, new[] { SwingLength, AtrPeriod, RsiPeriod, FastEmaPeriod, SlowEmaPeriod, MacdFast, MacdSlow, MacdSignal, VolumePeriod }.Max() * 3 + 8);
		_fast = new ExponentialMovingAverage { Length = FastEmaPeriod };
		_slow = new ExponentialMovingAverage { Length = SlowEmaPeriod };
		_rsi = new RelativeStrengthIndex { Length = RsiPeriod };
		_atr = new AverageTrueRange { Length = AtrPeriod };
		_macdFast = new ExponentialMovingAverage { Length = MacdFast };
		_macdSlow = new ExponentialMovingAverage { Length = MacdSlow };
		_macdSignal = new ExponentialMovingAverage { Length = MacdSignal };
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
		var macdFast = CandleValue(_macdFast, candle);
		var macdSlow = CandleValue(_macdSlow, candle);
		var signal = _macdFast.IsFormed && _macdSlow.IsFormed ? NumberValue(_macdSignal, macdFast - macdSlow, candle.OpenTime) : 0m;
		var volume = NumberValue(_volume, candle.TotalVolume, candle.OpenTime);
		if (!_fast.IsFormed || !_slow.IsFormed || !_rsi.IsFormed || !_atr.IsFormed || !_macdSignal.IsFormed || !_volume.IsFormed || _bars.Count <= SwingLength || !CanTrade)
			return;
		var previous = _bars.Skip(_bars.Count - SwingLength - 1).Take(SwingLength).ToArray();
		var high = previous.Max(b => b.HighPrice);
		var low = previous.Min(b => b.LowPrice);
		var bullish = candle.ClosePrice > high || candle.LowPrice < low && candle.ClosePrice > low && candle.ClosePrice > candle.OpenPrice;
		var bearish = candle.ClosePrice < low || candle.HighPrice > high && candle.ClosePrice < high && candle.ClosePrice < candle.OpenPrice;
		var liquid = candle.TotalVolume > volume && candle.HighPrice - candle.LowPrice >= MinimumAtrRatio * atr;
		if (liquid && bullish && fast > slow && rsi > 50m && macdFast - macdSlow > signal)
			ApplyTarget(Volume);
		else if (liquid && bearish && fast < slow && rsi < 50m && macdFast - macdSlow < signal)
			ApplyTarget(-Volume);
	}
}
