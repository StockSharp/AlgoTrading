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

/// <summary>Dynamic Breakout Master trading rules.</summary>
public class DynamicBreakoutMasterStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _donchianLength;
	private readonly StrategyParam<int> _ma1Length;
	private readonly StrategyParam<int> _ma2Length;
	private readonly StrategyParam<bool> _ma1IsEma;
	private readonly StrategyParam<bool> _ma2IsEma;
	private readonly StrategyParam<int> _rsiPeriod;
	private readonly StrategyParam<decimal> _rsiOversold;
	private readonly StrategyParam<decimal> _rsiOverbought;
	private readonly StrategyParam<int> _atrPeriod;
	private readonly StrategyParam<decimal> _atrMultiplier;
	private readonly StrategyParam<int> _volumeLength;
	private readonly StrategyParam<int> _tradingStartHour;
	private readonly StrategyParam<int> _tradingEndHour;
	private readonly StrategyParam<decimal> _riskPerTrade;
	private readonly StrategyParam<decimal> _rewardRatio;
	private readonly StrategyParam<decimal> _accountSize;
	private readonly StrategyParam<decimal> _stopAtrMultiplier;
	private readonly StrategyParam<decimal> _trailingStopAtrMultiplier;
	private DateTime _lastTime;
	private Order _pending;
	private int _breakoutSide;
	private decimal _breakoutLevel;

	/// <summary>Initializes the strategy parameters.</summary>
	public DynamicBreakoutMasterStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_donchianLength = Param<int>(nameof(DonchianLength), 20).SetDisplay(nameof(DonchianLength), "DonchianLength calculation length.", "Parameters");
		_ma1Length = Param<int>(nameof(Ma1Length), 20).SetDisplay(nameof(Ma1Length), "Ma1Length calculation length.", "Parameters");
		_ma2Length = Param<int>(nameof(Ma2Length), 50).SetDisplay(nameof(Ma2Length), "Ma2Length calculation length.", "Parameters");
		_ma1IsEma = Param<bool>("Ma1IsEma", true).SetDisplay("Ma1IsEma", "Ma1IsEma switch.", "Parameters");
		_ma2IsEma = Param<bool>("Ma2IsEma", true).SetDisplay("Ma2IsEma", "Ma2IsEma switch.", "Parameters");
		_rsiPeriod = Param<int>(nameof(RsiPeriod), 14).SetDisplay(nameof(RsiPeriod), "RsiPeriod calculation length.", "Parameters");
		_rsiOversold = Param<decimal>(nameof(RsiOversold), 30m).SetDisplay(nameof(RsiOversold), "RsiOversold threshold.", "Parameters");
		_rsiOverbought = Param<decimal>(nameof(RsiOverbought), 70m).SetDisplay(nameof(RsiOverbought), "RsiOverbought threshold.", "Parameters");
		_atrPeriod = Param<int>(nameof(AtrPeriod), 14).SetDisplay(nameof(AtrPeriod), "AtrPeriod calculation length.", "Parameters");
		_atrMultiplier = Param<decimal>(nameof(AtrMultiplier), 0m).SetDisplay(nameof(AtrMultiplier), "AtrMultiplier threshold.", "Parameters");
		_volumeLength = Param<int>(nameof(VolumeLength), 20).SetDisplay(nameof(VolumeLength), "VolumeLength calculation length.", "Parameters");
		_tradingStartHour = Param<int>(nameof(TradingStartHour), 0).SetDisplay(nameof(TradingStartHour), "TradingStartHour calculation length.", "Parameters");
		_tradingEndHour = Param<int>(nameof(TradingEndHour), 24).SetDisplay(nameof(TradingEndHour), "TradingEndHour calculation length.", "Parameters");
		_riskPerTrade = Param<decimal>(nameof(RiskPerTrade), 1m).SetDisplay(nameof(RiskPerTrade), "RiskPerTrade threshold.", "Parameters");
		_rewardRatio = Param<decimal>(nameof(RewardRatio), 2m).SetDisplay(nameof(RewardRatio), "RewardRatio threshold.", "Parameters");
		_accountSize = Param<decimal>(nameof(AccountSize), 100000m).SetDisplay(nameof(AccountSize), "AccountSize threshold.", "Parameters");
		_stopAtrMultiplier = Param<decimal>(nameof(StopAtrMultiplier), 2m).SetDisplay(nameof(StopAtrMultiplier), "StopAtrMultiplier threshold.", "Parameters");
		_trailingStopAtrMultiplier = Param<decimal>(nameof(TrailingStopAtrMultiplier), 2m).SetDisplay(nameof(TrailingStopAtrMultiplier), "TrailingStopAtrMultiplier threshold.", "Parameters");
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

	/// <summary>Ma1Length calculation length.</summary>
	public int Ma1Length
	{
		get => _ma1Length.Value;
		set => _ma1Length.Value = value;
	}

	/// <summary>Ma2Length calculation length.</summary>
	public int Ma2Length
	{
		get => _ma2Length.Value;
		set => _ma2Length.Value = value;
	}

	/// <summary>Ma1IsEma switch.</summary>
	public bool IsMa1Ema
	{
		get => _ma1IsEma.Value;
		set => _ma1IsEma.Value = value;
	}

	/// <summary>Ma2IsEma switch.</summary>
	public bool IsMa2Ema
	{
		get => _ma2IsEma.Value;
		set => _ma2IsEma.Value = value;
	}

	/// <summary>RsiPeriod calculation length.</summary>
	public int RsiPeriod
	{
		get => _rsiPeriod.Value;
		set => _rsiPeriod.Value = value;
	}

	/// <summary>RsiOversold threshold.</summary>
	public decimal RsiOversold
	{
		get => _rsiOversold.Value;
		set => _rsiOversold.Value = value;
	}

	/// <summary>RsiOverbought threshold.</summary>
	public decimal RsiOverbought
	{
		get => _rsiOverbought.Value;
		set => _rsiOverbought.Value = value;
	}

	/// <summary>AtrPeriod calculation length.</summary>
	public int AtrPeriod
	{
		get => _atrPeriod.Value;
		set => _atrPeriod.Value = value;
	}

	/// <summary>AtrMultiplier threshold.</summary>
	public decimal AtrMultiplier
	{
		get => _atrMultiplier.Value;
		set => _atrMultiplier.Value = value;
	}

	/// <summary>VolumeLength calculation length.</summary>
	public int VolumeLength
	{
		get => _volumeLength.Value;
		set => _volumeLength.Value = value;
	}

	/// <summary>TradingStartHour calculation length.</summary>
	public int TradingStartHour
	{
		get => _tradingStartHour.Value;
		set => _tradingStartHour.Value = value;
	}

	/// <summary>TradingEndHour calculation length.</summary>
	public int TradingEndHour
	{
		get => _tradingEndHour.Value;
		set => _tradingEndHour.Value = value;
	}

	/// <summary>RiskPerTrade threshold.</summary>
	public decimal RiskPerTrade
	{
		get => _riskPerTrade.Value;
		set => _riskPerTrade.Value = value;
	}

	/// <summary>RewardRatio threshold.</summary>
	public decimal RewardRatio
	{
		get => _rewardRatio.Value;
		set => _rewardRatio.Value = value;
	}

	/// <summary>AccountSize threshold.</summary>
	public decimal AccountSize
	{
		get => _accountSize.Value;
		set => _accountSize.Value = value;
	}

	/// <summary>StopAtrMultiplier threshold.</summary>
	public decimal StopAtrMultiplier
	{
		get => _stopAtrMultiplier.Value;
		set => _stopAtrMultiplier.Value = value;
	}

	/// <summary>TrailingStopAtrMultiplier threshold.</summary>
	public decimal TrailingStopAtrMultiplier
	{
		get => _trailingStopAtrMultiplier.Value;
		set => _trailingStopAtrMultiplier.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_breakoutSide = 0; _breakoutLevel = 0m;
		_priceArea = null;
		_indicators.Clear();
		_windows.Clear();
		_entryPrice = _filledPosition = _bestPrice = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || DonchianLength < 1 || Ma1Length < 1 || Ma2Length < 1 || RsiPeriod < 1 || RsiOversold < 0m || RsiOverbought > 100m || RsiOversold >= RsiOverbought || AtrPeriod < 1 || AtrMultiplier < 0m || VolumeLength < 1 || TradingStartHour < 0 || TradingStartHour > 23 || TradingEndHour < 0 || TradingEndHour > 24 || TradingStartHour == TradingEndHour || RiskPerTrade <= 0m || RiskPerTrade > 100m || RewardRatio <= 0m || AccountSize <= 0m || StopAtrMultiplier <= 0m || TrailingStopAtrMultiplier < 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = _priceArea = CreateChartArea();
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
		var ma1 = IsMa1Ema ? Ema("ma1", Ma1Length, candle.ClosePrice, candle.OpenTime) : Mean("ma1", Ma1Length, candle.ClosePrice); var ma2 = IsMa2Ema ? Ema("ma2", Ma2Length, candle.ClosePrice, candle.OpenTime) : Mean("ma2", Ma2Length, candle.ClosePrice);
		var rsi = Rsi("rsi", RsiPeriod, candle.ClosePrice, candle.OpenTime); var atr = Atr("atr", AtrPeriod, candle); var volumes = Window("volume", candle.TotalVolume, VolumeLength + 1);
		var highs = Window("high", candle.HighPrice, DonchianLength + 1); var lows = Window("low", candle.LowPrice, DonchianLength + 1);
		if (ma1 is null || ma2 is null || rsi is null || atr is not > 0m || volumes.Count < VolumeLength + 1 || highs.Count < DonchianLength + 1) return;
		var upper = highs.Take(DonchianLength).Max(); var lower = lows.Take(DonchianLength).Min();
		var up = candle.ClosePrice > upper; var down = candle.ClosePrice < lower;
		if (up) { _breakoutSide = 1; _breakoutLevel = upper; } else if (down) { _breakoutSide = -1; _breakoutLevel = lower; }
		var pullbackLong = _breakoutSide == 1 && candle.LowPrice <= _breakoutLevel && candle.ClosePrice > _breakoutLevel;
		var pullbackShort = _breakoutSide == -1 && candle.HighPrice >= _breakoutLevel && candle.ClosePrice < _breakoutLevel;
		if (!CanTrade()) return;
		if (Position != 0m && (Risk(candle.ClosePrice, atr.Value * StopAtrMultiplier, atr.Value * StopAtrMultiplier * RewardRatio, atr.Value * TrailingStopAtrMultiplier) || Position > 0m && (rsi >= RsiOverbought || ma1 < ma2) || Position < 0m && (rsi <= RsiOversold || ma1 > ma2))) { MoveTo(0m); return; }
		if (rsi <= RsiOversold || rsi >= RsiOverbought || atr <= AtrMultiplier || candle.TotalVolume <= volumes.Take(VolumeLength).Average() || !InSession(candle.OpenTime, TradingStartHour, TradingEndHour)) return;
		var step = Security.VolumeStep ?? 0.001m; var quantity = Math.Floor(Math.Min(AccountSize * RiskPerTrade / 100m / (atr.Value * StopAtrMultiplier), Security.MaxVolume ?? decimal.MaxValue) / step) * step;
		if (quantity < (Security.MinVolume ?? step)) return;
		if ((up || pullbackLong) && ma1 > ma2 && Position <= 0m) MoveTo(quantity);
		else if ((down || pullbackShort) && ma1 < ma2 && Position >= 0m) MoveTo(-quantity);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>(null) : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private decimal? Ema(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new ExponentialMovingAverage { Length = length }), value, time);

	private IChartArea _priceArea;
	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (_indicators.TryGetValue(key, out var indicator))
			return indicator;

		indicator = create();
		_indicators.Add(key, indicator);
		if (_priceArea is { } area && key is "ma1" or "ma2")
		{
			var line = DrawIndicator(area, indicator);
			indicator.Changed += (_, value) =>
			{
				var data = area.Chart.CreateData();
				data.Group(value.Time).Add(line, value);
				area.Chart.Draw(data);
			};
		}
		return indicator;
	}

	private decimal? Rsi(string key, int length, decimal value, DateTime time) => Read(Indicator(key, () => new RelativeStrengthIndex { Length = length }), value, time);

	private decimal? Atr(string key, int length, ICandleMessage candle) => ReadCandle(Indicator(key, () => new AverageTrueRange { Length = length }), candle);

	private static decimal? ReadCandle(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(new CandleIndicatorValue(indicator, candle));
		return indicator.IsFormed && !value.IsEmpty ? value.GetValue<decimal>() : null;
	}

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

	private decimal? Mean(string key, int length, decimal value)
	{
		var values = Window(key, value, length);
		return values.Count < length ? null : values.Average();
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

	private static bool InSession(DateTime time, int start, int end) => start < end ? time.Hour >= start && time.Hour < end : time.Hour >= start || time.Hour < end;
}
