namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Donchian WMA Crossover trading rules.</summary>
public class DonchianWmaCrossoverStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _donchianLength;
	private readonly StrategyParam<int> _wmaLength;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private readonly StrategyParam<int> _tradingYear;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousDifference;
	private decimal? _previousWma;

	/// <summary>Initializes the strategy parameters.</summary>
	public DonchianWmaCrossoverStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_donchianLength = Param<int>(nameof(DonchianLength), 7).SetDisplay(nameof(DonchianLength), "DonchianLength calculation length.", "Parameters");
		_wmaLength = Param<int>(nameof(WmaLength), 62).SetDisplay(nameof(WmaLength), "WmaLength calculation length.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 0.01m).SetDisplay(nameof(TakeProfitPercent), "TakeProfitPercent threshold.", "Parameters");
		_tradingYear = Param<int>(nameof(TradingYear), 2025).SetDisplay(nameof(TradingYear), "TradingYear calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

		OwnTradeReceived += TrackFill;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>DonchianLength calculation length.</summary>
	public int DonchianLength
	{
		get => _donchianLength.Value;
		set => _donchianLength.Value = value;
	}

	/// <summary>WmaLength calculation length.</summary>
	public int WmaLength
	{
		get => _wmaLength.Value;
		set => _wmaLength.Value = value;
	}

	/// <summary>TakeProfitPercent threshold.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
	}

	/// <summary>TradingYear calculation length.</summary>
	public int TradingYear
	{
		get => _tradingYear.Value;
		set => _tradingYear.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousDifference = _previousWma = null;
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || DonchianLength < 1 || WmaLength < 1 || TakeProfitPercent <= 0m || TradingYear < 1 || TradingYear > 9999)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var lows = Window("low", candle.LowPrice, DonchianLength); var wma = Wma("close", WmaLength, candle.ClosePrice);
		if (lows.Count < DonchianLength || wma is null) return;
		var difference = lows.Min() - wma.Value; var before = _previousDifference; var beforeWma = _previousWma; _previousDifference = difference; _previousWma = wma;
		if (!CanTrade()) return;
		if (Position > 0m && (candle.OpenTime.Year != TradingYear || Risk(candle.ClosePrice, 0m, _entryPrice * TakeProfitPercent / 100m, 0m) || before >= 0m && difference < 0m && wma < beforeWma)) MoveTo(0m);
		else if (Position == 0m && candle.OpenTime.Year == TradingYear && before <= 0m && difference > 0m) MoveTo(Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

	private decimal? Wma(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Select((v, i) => v * (i + 1)).Sum() / (length * (length + 1m) / 2m);
	}

	private decimal _entryPrice;
	private decimal _filledPosition;
	private decimal _bestPrice;

	private void TrackFill(Subscription subscription, MyTrade trade)
	{
		var current = Position;
		if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition)) _entryPrice = trade.Trade.Price;
		else if (Math.Abs(current) > Math.Abs(_filledPosition)) _entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
		if (current != 0m && (Math.Sign(current) != Math.Sign(_filledPosition) || Math.Abs(current) > Math.Abs(_filledPosition))) _bestPrice = _entryPrice;
		_filledPosition = current;
	}

	private bool Risk(decimal price, decimal stopDistance, decimal profitDistance, decimal trailingDistance)
	{
		if (Position == 0m) return false;
		var direction = Math.Sign(Position);
		_bestPrice = direction > 0 ? Math.Max(_bestPrice, price) : Math.Min(_bestPrice, price);
		return stopDistance > 0m && (price - _entryPrice) * direction <= -stopDistance
			|| profitDistance > 0m && (price - _entryPrice) * direction >= profitDistance
			|| trailingDistance > 0m && (_bestPrice - price) * direction >= trailingDistance;
	}

}
