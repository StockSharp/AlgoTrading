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

/// <summary>Bias Ratio strategy.</summary>
public class BiasRatioStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pMaPeriod;
	private readonly StrategyParam<decimal> _pBiasThreshold;
	private ExponentialMovingAverage _ema;
	private SimpleMovingAverage _sma;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BiasRatioStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pMaPeriod = Param(nameof(MaPeriod), 200).SetGreaterThanZero()
			.SetDisplay("MA Period", "Moving average period", "Indicators");
		_pBiasThreshold = Param(nameof(BiasThreshold), 0.025m).SetDisplay("Bias Threshold", "Price deviation ratio from MA", "Trading");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Ma Period.</summary>
	public int MaPeriod
	{
		get => _pMaPeriod.Value;
		set => _pMaPeriod.Value = value;
	}

	/// <summary>Bias Threshold.</summary>
	public decimal BiasThreshold
	{
		get => _pBiasThreshold.Value;
		set => _pBiasThreshold.Value = value;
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
		_lastTime = default;
		_pendingOrder = null;

	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_ema = new ExponentialMovingAverage { Length = MaPeriod };
		_sma = new SimpleMovingAverage { Length = MaPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _ema);
			Plot(area, _sma);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var ema = CandleValue(_ema, candle);
		var sma = CandleValue(_sma, candle);
		if (!_sma.IsFormed || ema <= 0m || sma <= 0m)
			return;
		var isBuy = candle.ClosePrice / ema >= 1m + BiasThreshold;
		var isSell = candle.ClosePrice / sma <= 1m - BiasThreshold;
		if (!CanTrade)
			return;
		if (isBuy && Position <= 0m)
			ApplyTarget(Volume);
		else if (isSell && Position >= 0m)
			ApplyTarget(-Volume);
	}

}
