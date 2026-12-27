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

/// <summary>Energy Advanced Policy strategy.</summary>
public class EnergyAdvancedPolicyStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastLength;
	private readonly StrategyParam<int> _pSlowLength;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<decimal> _pRsiOverbought;
	private readonly StrategyParam<int> _pBbLength;
	private readonly StrategyParam<decimal> _pBbMult;
	private readonly StrategyParam<decimal> _pBbSqueezePercent;
	private readonly StrategyParam<decimal> _pNewsSentiment;
	private readonly StrategyParam<bool> _pIsNewsFilterEnabled;
	private readonly StrategyParam<bool> _pIsPolicyDetectionEnabled;
	private readonly StrategyParam<decimal> _pPolicyVolumeThreshold;
	private readonly StrategyParam<decimal> _pPolicyPriceThreshold;
	private readonly StrategyParam<DataType> _pCandleType;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private RelativeStrengthIndex _rsi;
	private SimpleMovingAverage _mean;
	private StandardDeviation _deviation;
	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;

	/// <summary>Initializes the strategy parameters.</summary>
	public EnergyAdvancedPolicyStrategy()
	{
		_pFastLength = Param(nameof(FastLength), 21).SetGreaterThanZero()
			.SetDisplay("Fast Length", "Fast Length", "Strategy");
		_pSlowLength = Param(nameof(SlowLength), 55).SetGreaterThanZero()
			.SetDisplay("Slow Length", "Slow Length", "Strategy");
		_pRsiLength = Param(nameof(RsiLength), 14).SetGreaterThanZero()
			.SetDisplay("Rsi Length", "Rsi Length", "Strategy");
		_pRsiOverbought = Param(nameof(RsiOverbought), 70m)
			.SetDisplay("Rsi Overbought", "Rsi Overbought", "Strategy");
		_pBbLength = Param(nameof(BbLength), 20).SetGreaterThanZero()
			.SetDisplay("Bb Length", "Bb Length", "Strategy");
		_pBbMult = Param(nameof(BbMult), 2m)
			.SetDisplay("Bb Mult", "Bb Mult", "Strategy");
		_pBbSqueezePercent = Param(nameof(BbSqueezePercent), 1m)
			.SetDisplay("Bb Squeeze Percent", "Bb Squeeze Percent", "Strategy");
		_pNewsSentiment = Param(nameof(NewsSentiment), 0m)
			.SetDisplay("News Sentiment", "News Sentiment", "Strategy");
		_pIsNewsFilterEnabled = Param(nameof(IsNewsFilterEnabled), false)
			.SetDisplay("Is News Filter Enabled", "Is News Filter Enabled", "Strategy");
		_pIsPolicyDetectionEnabled = Param(nameof(IsPolicyDetectionEnabled), false)
			.SetDisplay("Is Policy Detection Enabled", "Is Policy Detection Enabled", "Strategy");
		_pPolicyVolumeThreshold = Param(nameof(PolicyVolumeThreshold), 2m)
			.SetDisplay("Policy Volume Threshold", "Policy Volume Threshold", "Strategy");
		_pPolicyPriceThreshold = Param(nameof(PolicyPriceThreshold), 1m)
			.SetDisplay("Policy Price Threshold", "Policy Price Threshold", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame())
			.SetDisplay("Candle Type", "Candle Type", "Strategy");
	}

	/// <summary>Fast Length.</summary>
	public int FastLength
	{
		get => _pFastLength.Value;
		set => _pFastLength.Value = value;
	}

	/// <summary>Slow Length.</summary>
	public int SlowLength
	{
		get => _pSlowLength.Value;
		set => _pSlowLength.Value = value;
	}

	/// <summary>Rsi Length.</summary>
	public int RsiLength
	{
		get => _pRsiLength.Value;
		set => _pRsiLength.Value = value;
	}

	/// <summary>Rsi Overbought.</summary>
	public decimal RsiOverbought
	{
		get => _pRsiOverbought.Value;
		set => _pRsiOverbought.Value = value;
	}

	/// <summary>Bb Length.</summary>
	public int BbLength
	{
		get => _pBbLength.Value;
		set => _pBbLength.Value = value;
	}

	/// <summary>Bb Mult.</summary>
	public decimal BbMult
	{
		get => _pBbMult.Value;
		set => _pBbMult.Value = value;
	}

	/// <summary>Bb Squeeze Percent.</summary>
	public decimal BbSqueezePercent
	{
		get => _pBbSqueezePercent.Value;
		set => _pBbSqueezePercent.Value = value;
	}

	/// <summary>News Sentiment.</summary>
	public decimal NewsSentiment
	{
		get => _pNewsSentiment.Value;
		set => _pNewsSentiment.Value = value;
	}

	/// <summary>Is News Filter Enabled.</summary>
	public bool IsNewsFilterEnabled
	{
		get => _pIsNewsFilterEnabled.Value;
		set => _pIsNewsFilterEnabled.Value = value;
	}

	/// <summary>Is Policy Detection Enabled.</summary>
	public bool IsPolicyDetectionEnabled
	{
		get => _pIsPolicyDetectionEnabled.Value;
		set => _pIsPolicyDetectionEnabled.Value = value;
	}

	/// <summary>Policy Volume Threshold.</summary>
	public decimal PolicyVolumeThreshold
	{
		get => _pPolicyVolumeThreshold.Value;
		set => _pPolicyVolumeThreshold.Value = value;
	}

	/// <summary>Policy Price Threshold.</summary>
	public decimal PolicyPriceThreshold
	{
		get => _pPolicyPriceThreshold.Value;
		set => _pPolicyPriceThreshold.Value = value;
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
		_capacity = Math.Max(8, new[] { FastLength, SlowLength, RsiLength, BbLength }.Max() * 3 + 8);
		_fast = new ExponentialMovingAverage { Length = FastLength };
		_slow = new ExponentialMovingAverage { Length = SlowLength };
		_rsi = new RelativeStrengthIndex { Length = RsiLength };
		_mean = new SimpleMovingAverage { Length = BbLength };
		_deviation = new StandardDeviation { Length = BbLength };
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
		var mean = CandleValue(_mean, candle);
		var deviation = CandleValue(_deviation, candle);
		var averageVolume = _bars.Count > BbLength ? _bars.Skip(_bars.Count - BbLength - 1).Take(BbLength).Average(b => b.TotalVolume) : 0m;
		if (!_fast.IsFormed || !_slow.IsFormed || !_rsi.IsFormed || !_mean.IsFormed || !_deviation.IsFormed || _bars.Count <= BbLength)
			return;
		var previous = _bars[^2].ClosePrice;
		var sentiment = NewsSentiment;
		if (IsPolicyDetectionEnabled && previous > 0m && candle.TotalVolume > averageVolume * PolicyVolumeThreshold)
		{
			var change = 100m * (candle.ClosePrice / previous - 1m);
			if (Math.Abs(change) > PolicyPriceThreshold)
				sentiment = Math.Sign(change);
		}
		if (!CanTrade)
			return;
		if (Position > 0m && (rsi > RsiOverbought || fast <= slow))
			ApplyTarget(0m);
		else if (Position == 0m && fast > slow && rsi < RsiOverbought && mean > 0m
			&& 200m * BbMult * deviation / mean > BbSqueezePercent && (!IsNewsFilterEnabled || sentiment > 0m))
			ApplyTarget(Volume);
	}
}
