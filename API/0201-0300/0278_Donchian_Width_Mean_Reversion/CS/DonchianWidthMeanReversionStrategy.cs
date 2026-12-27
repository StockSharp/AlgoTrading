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

/// <summary>Donchian Width Mean Reversion strategy.</summary>
public class DonchianWidthMeanReversionStrategy : Strategy
{
	private readonly StrategyParam<int> _pDonchianPeriod;
	private readonly StrategyParam<int> _pLookbackPeriod;
	private readonly StrategyParam<decimal> _pDeviationMultiplier;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private DonchianChannels _channel;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private readonly Queue<decimal> _samples = [];
	private int _cooldown;
	private bool _wasBelow;
	private bool _wasAbove;
	private bool _hasBand;

	/// <summary>Initializes the strategy parameters.</summary>
	public DonchianWidthMeanReversionStrategy()
	{
		_pDonchianPeriod = Param(nameof(DonchianPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Donchian Period", "Donchian Channel period", "Indicators")
			.SetOptimize(10, 50, 5);
		_pLookbackPeriod = Param(nameof(LookbackPeriod), 20)
			.SetGreaterThanZero()
			.SetDisplay("Lookback Period", "Lookback period for width statistics", "Strategy Parameters")
			.SetOptimize(10, 50, 5);
		_pDeviationMultiplier = Param(nameof(DeviationMultiplier), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Deviation Multiplier", "Deviation multiplier for mean reversion detection", "Strategy Parameters")
			.SetOptimize(1m, 3m, 0.5m);
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetGreaterThanZero()
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk Management");
		_pCooldownBars = Param(nameof(CooldownBars), 1200)
			.SetRange(1, 5000)
			.SetDisplay("Cooldown Bars", "Bars to wait between orders", "Risk Management");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Candle type for strategy", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Donchian Period.</summary>
	public int DonchianPeriod
	{
		get => _pDonchianPeriod.Value;
		set => _pDonchianPeriod.Value = value;
	}

	/// <summary>Lookback Period.</summary>
	public int LookbackPeriod
	{
		get => _pLookbackPeriod.Value;
		set => _pLookbackPeriod.Value = value;
	}

	/// <summary>Deviation Multiplier.</summary>
	public decimal DeviationMultiplier
	{
		get => _pDeviationMultiplier.Value;
		set => _pDeviationMultiplier.Value = value;
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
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
		_samples.Clear();
		_cooldown = default;
		_wasBelow = default;
		_wasAbove = default;
		_hasBand = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_channel = new DonchianChannels { Length = DonchianPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(0m, UnitTypes.Absolute), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
		foreach (var field in new[] { Level1Fields.BestBidPrice, Level1Fields.BestAskPrice })
		{
			var quote = new Subscription(DataType.Level1, Security);
			quote.MarketData.BuildField = field;
			SubscribeLevel1(quote).Start();
		}
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _channel);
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
		var channel = (DonchianChannelsValue)_channel.Process(candle);
		if (!_channel.IsFormed || channel.UpperBand is not decimal high || channel.LowerBand is not decimal low)
			return;
		var indicatorValue = high - low;
		var value = indicatorValue;
		_samples.Enqueue(value);
		if (_samples.Count > LookbackPeriod)
			_samples.Dequeue();
		if (_samples.Count < LookbackPeriod)
			return;
		var mean = _samples.Average();
		var sd = (decimal)Math.Sqrt((double)_samples.Average(v => (v - mean) * (v - mean)));
		var lower = mean - DeviationMultiplier * sd;
		var upper = mean + DeviationMultiplier * sd;
		var returnedFromLow = _hasBand && _wasBelow && value >= lower;
		var returnedFromHigh = _hasBand && _wasAbove && value <= upper;
		_wasBelow = value < lower;
		_wasAbove = value > upper;
		_hasBand = true;
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			if (Position > 0m ? value >= mean : value <= mean)
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
			return;
		}
		if (cooling || sd <= 0m)
			return;
		var side = returnedFromLow ? 1 : returnedFromHigh ? -1 : 0;
		if (side == 0)
			return;
		ApplyTarget(side * Volume);
		_cooldown = CooldownBars;
	}
}
