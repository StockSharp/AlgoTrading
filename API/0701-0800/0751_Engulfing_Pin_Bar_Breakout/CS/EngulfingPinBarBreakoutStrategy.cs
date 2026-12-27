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

/// <summary>Engulfing Pin Bar Breakout strategy.</summary>
public class EngulfingPinBarBreakoutStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pLongProfitRatio;
	private readonly StrategyParam<decimal> _pShortProfitRatio;
	private readonly StrategyParam<decimal> _pRiskPercent;
	private readonly StrategyParam<DataType> _pCandleType;

	private readonly List<ICandleMessage> _bars = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	private int _capacity;
	private decimal _entryPrice;
	private decimal _filledPosition;
	private decimal _signalStop;
	private decimal _takePrice;

	/// <summary>Initializes the strategy parameters.</summary>
	public EngulfingPinBarBreakoutStrategy()
	{
		_pLongProfitRatio = Param(nameof(LongProfitRatio), 5m)
			.SetDisplay("Long Profit Ratio", "Long Profit Ratio", "Strategy");
		_pShortProfitRatio = Param(nameof(ShortProfitRatio), 4m)
			.SetDisplay("Short Profit Ratio", "Short Profit Ratio", "Strategy");
		_pRiskPercent = Param(nameof(RiskPercent), 0.02m)
			.SetDisplay("Risk Percent", "Risk Percent", "Strategy");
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
				var side = Math.Sign(Position);
				_takePrice = _entryPrice + side * Math.Abs(_entryPrice - _signalStop) * (side > 0 ? LongProfitRatio : ShortProfitRatio);
			}
		};
	}

	/// <summary>Long Profit Ratio.</summary>
	public decimal LongProfitRatio
	{
		get => _pLongProfitRatio.Value;
		set => _pLongProfitRatio.Value = value;
	}

	/// <summary>Short Profit Ratio.</summary>
	public decimal ShortProfitRatio
	{
		get => _pShortProfitRatio.Value;
		set => _pShortProfitRatio.Value = value;
	}

	/// <summary>Risk Percent.</summary>
	public decimal RiskPercent
	{
		get => _pRiskPercent.Value;
		set => _pRiskPercent.Value = value;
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
		_signalStop = default;
		_takePrice = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		if (RiskPercent <= 0m || RiskPercent > 1m)
			throw new InvalidOperationException("RiskPercent must be a fraction in (0, 1].");
		base.OnStarted2(time);
		ResetState();
		_capacity = 8;

		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_bars.Add(candle);
		if (_bars.Count > _capacity)
			_bars.RemoveAt(0);
		if (_bars.Count < 3 || !CanTrade)
			return;
		var price = candle.ClosePrice;
		if (Position != 0m)
		{
			if (Position > 0m ? price <= _signalStop || price >= _takePrice : price >= _signalStop || price <= _takePrice)
				ApplyTarget(0m);
			return;
		}
		var signal = _bars[^2];
		var previous = _bars[^3];
		var body = Math.Abs(signal.ClosePrice - signal.OpenPrice);
		var upper = signal.HighPrice - Math.Max(signal.OpenPrice, signal.ClosePrice);
		var lower = Math.Min(signal.OpenPrice, signal.ClosePrice) - signal.LowPrice;
		var bullish = body > 0m && lower >= body * 2m && upper <= body
			|| signal.ClosePrice > signal.OpenPrice && previous.ClosePrice < previous.OpenPrice && signal.OpenPrice <= previous.ClosePrice && signal.ClosePrice >= previous.OpenPrice;
		var bearish = body > 0m && upper >= body * 2m && lower <= body
			|| signal.ClosePrice < signal.OpenPrice && previous.ClosePrice > previous.OpenPrice && signal.OpenPrice >= previous.ClosePrice && signal.ClosePrice <= previous.OpenPrice;
		var side = bullish && price > signal.HighPrice ? 1 : bearish && price < signal.LowPrice ? -1 : 0;
		if (side == 0)
			return;
		_signalStop = side > 0 ? signal.LowPrice : signal.HighPrice;
		var risk = Math.Abs(price - _signalStop);
		if (risk <= 0m)
			return;
		var cash = Portfolio.CurrentValue ?? throw new InvalidOperationException("Current portfolio value is required for risk sizing.");
		var quantity = Math.Min(Volume, cash * RiskPercent / risk);
		if (Security.VolumeStep is decimal step && step > 0m)
			quantity = Math.Floor(quantity / step) * step;
		if (quantity > 0m)
			ApplyTarget(side * quantity);
	}
}
