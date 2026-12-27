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

/// <summary>Eth Usdt Ema Crossover strategy.</summary>
public class EthUsdtEmaCrossoverStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastEmaPeriod;
	private readonly StrategyParam<int> _pSlowEmaPeriod;
	private readonly StrategyParam<int> _pTrendEmaPeriod;
	private readonly StrategyParam<int> _pRsiPeriod;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<int> _pAtrAveragePeriod;
	private readonly StrategyParam<int> _pVolumePeriod;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private ExponentialMovingAverage _trend;
	private RelativeStrengthIndex _rsi;
	private AverageTrueRange _atr;
	private SimpleMovingAverage _atrAverage;
	private SimpleMovingAverage _volume;
	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;
	private decimal? _previousFast;
	private decimal? _previousSlow;

	/// <summary>Initializes the strategy parameters.</summary>
	public EthUsdtEmaCrossoverStrategy()
	{
		_pFastEmaPeriod = Param(nameof(FastEmaPeriod), 20).SetGreaterThanZero()
			.SetDisplay("Fast Ema Period", "Fast Ema Period", "Strategy");
		_pSlowEmaPeriod = Param(nameof(SlowEmaPeriod), 50).SetGreaterThanZero()
			.SetDisplay("Slow Ema Period", "Slow Ema Period", "Strategy");
		_pTrendEmaPeriod = Param(nameof(TrendEmaPeriod), 200).SetGreaterThanZero()
			.SetDisplay("Trend Ema Period", "Trend Ema Period", "Strategy");
		_pRsiPeriod = Param(nameof(RsiPeriod), 14).SetGreaterThanZero()
			.SetDisplay("Rsi Period", "Rsi Period", "Strategy");
		_pAtrPeriod = Param(nameof(AtrPeriod), 14).SetGreaterThanZero()
			.SetDisplay("Atr Period", "Atr Period", "Strategy");
		_pAtrAveragePeriod = Param(nameof(AtrAveragePeriod), 10).SetGreaterThanZero()
			.SetDisplay("Atr Average Period", "Atr Average Period", "Strategy");
		_pVolumePeriod = Param(nameof(VolumePeriod), 20).SetGreaterThanZero()
			.SetDisplay("Volume Period", "Volume Period", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame())
			.SetDisplay("Candle Type", "Candle Type", "Strategy");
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

	/// <summary>Trend Ema Period.</summary>
	public int TrendEmaPeriod
	{
		get => _pTrendEmaPeriod.Value;
		set => _pTrendEmaPeriod.Value = value;
	}

	/// <summary>Rsi Period.</summary>
	public int RsiPeriod
	{
		get => _pRsiPeriod.Value;
		set => _pRsiPeriod.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Atr Average Period.</summary>
	public int AtrAveragePeriod
	{
		get => _pAtrAveragePeriod.Value;
		set => _pAtrAveragePeriod.Value = value;
	}

	/// <summary>Volume Period.</summary>
	public int VolumePeriod
	{
		get => _pVolumePeriod.Value;
		set => _pVolumePeriod.Value = value;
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
		_previousFast = default;
		_previousSlow = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_capacity = Math.Max(8, new[] { FastEmaPeriod, SlowEmaPeriod, TrendEmaPeriod, RsiPeriod, AtrPeriod, AtrAveragePeriod, VolumePeriod }.Max() * 3 + 8);
		_fast = new ExponentialMovingAverage { Length = FastEmaPeriod };
		_slow = new ExponentialMovingAverage { Length = SlowEmaPeriod };
		_trend = new ExponentialMovingAverage { Length = TrendEmaPeriod };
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
		var trend = CandleValue(_trend, candle);
		var rsi = CandleValue(_rsi, candle);
		var atr = CandleValue(_atr, candle);
		var atrAverage = _atr.IsFormed ? NumberValue(_atrAverage, atr, candle.OpenTime) : 0m;
		var volume = NumberValue(_volume, candle.TotalVolume, candle.OpenTime);
		var oldFast = _previousFast;
		var oldSlow = _previousSlow;
		if (_fast.IsFormed && _slow.IsFormed)
		{
			_previousFast = fast;
			_previousSlow = slow;
		}
		if (!_fast.IsFormed || !_slow.IsFormed || !_trend.IsFormed || !_rsi.IsFormed || !_atr.IsFormed || !_atrAverage.IsFormed || !_volume.IsFormed || oldFast is null || oldSlow is null || !CanTrade)
			return;
		var common = atr > atrAverage && candle.TotalVolume > volume;
		if (common && oldFast <= oldSlow && fast > slow && candle.ClosePrice > trend && rsi > 30m)
			ApplyTarget(Volume);
		else if (common && oldFast >= oldSlow && fast < slow && candle.ClosePrice < trend && rsi < 70m)
			ApplyTarget(-Volume);
	}
}
