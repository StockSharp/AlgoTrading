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

/// <summary>Bitcoin Exponential Profit strategy.</summary>
public class BitcoinExponentialProfitStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastLength;
	private readonly StrategyParam<int> _pSlowLength;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<decimal> _pRiskPercent;
	private readonly StrategyParam<decimal> _pRewardMultiplier;
	private readonly StrategyParam<decimal> _pTrailingPercent;
	private decimal? _previousDifference;
	private decimal _initialEquity;
	private ExponentialMovingAverage _fast;
	private ExponentialMovingAverage _slow;
	private decimal _peak;
	private decimal _fillPosition, _entryPrice;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BitcoinExponentialProfitStrategy()
	{
		_pFastLength = Param(nameof(FastLength), 9).SetGreaterThanZero()
			.SetDisplay("Fast EMA", "Fast EMA length", "Indicators");
		_pSlowLength = Param(nameof(SlowLength), 21).SetGreaterThanZero()
			.SetDisplay("Slow EMA", "Slow EMA length", "Indicators");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pRiskPercent = Param(nameof(RiskPercent), 1m).SetDisplay("Risk Percent", "Risk Percent", "Strategy");
		_pRewardMultiplier = Param(nameof(RewardMultiplier), 2m).SetDisplay("Reward Multiplier", "Reward Multiplier", "Strategy");
		_pTrailingPercent = Param(nameof(TrailingPercent), 0.5m).SetDisplay("Trailing Percent", "Trailing Percent", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
		OwnTradeReceived += (_, trade) => RecordFill(trade);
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

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Risk Percent.</summary>
	public decimal RiskPercent
	{
		get => _pRiskPercent.Value;
		set => _pRiskPercent.Value = value;
	}

	/// <summary>Reward Multiplier.</summary>
	public decimal RewardMultiplier
	{
		get => _pRewardMultiplier.Value;
		set => _pRewardMultiplier.Value = value;
	}

	/// <summary>Trailing Percent.</summary>
	public decimal TrailingPercent
	{
		get => _pTrailingPercent.Value;
		set => _pTrailingPercent.Value = value;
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
		_peak = 0m;
		_previousDifference = null;
		_initialEquity = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_fast = new ExponentialMovingAverage { Length = FastLength };
		_slow = new ExponentialMovingAverage { Length = SlowLength };
		_initialEquity = Portfolio?.CurrentValue ?? 0m;
		if (_initialEquity <= 0m || RiskPercent <= 0m || RiskPercent >= 100m || RewardMultiplier <= 0m || TrailingPercent <= 0m)
			throw new InvalidOperationException("Positive equity and valid risk, reward and trailing parameters are required.");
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		var fast = CandleValue(_fast, candle);
		var slow = CandleValue(_slow, candle);

		if (!_fast.IsFormed || !_slow.IsFormed)
			return;
		var previous = _previousDifference;
		_previousDifference = fast - slow;
		if (previous is null)
			return;
		var equity = Math.Max(0m, _initialEquity + PnL);
		var riskBudget = equity * RiskPercent / 100m;
		var riskPerUnit = candle.ClosePrice * RiskPercent / 100m;
		var step = Security.VolumeStep ?? 1m;
		var quantity = Math.Floor(riskBudget / riskPerUnit / step) * step;
		if (Security.MaxVolume is decimal maximum)
			quantity = Math.Min(quantity, Math.Floor(maximum / step) * step);
		var isBuy = previous <= 0m && fast > slow && quantity >= (Security.MinVolume ?? Security.VolumeStep ?? 1m);
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		decimal? target = null;
		if (Position > 0m && (previous >= 0m && fast < slow || candle.ClosePrice <= _entryPrice * (1m - RiskPercent / 100m) || candle.ClosePrice >= _entryPrice * (1m + RiskPercent * RewardMultiplier / 100m) || candle.ClosePrice <= _peak * (1m - TrailingPercent / 100m)))
			target = 0m;
		if (isBuy && Position <= 0m)
			target = quantity;
		if (target is decimal next && next != Position)
		{
			ApplyTarget(next);
			if (next != 0m)
				_peak = candle.ClosePrice;
		}
	}

}
