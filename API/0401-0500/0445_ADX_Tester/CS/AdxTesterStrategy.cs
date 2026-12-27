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
/// <summary>ADX Tester strategy.</summary>
public class AdxTesterStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pAdxLength;
	private readonly StrategyParam<int> _pAdxKeyLevel;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<int> _pMomentumLength;
	private readonly StrategyParam<bool> _pIsMomentumExitEnabled;
	private AverageDirectionalIndex _adx;
	private LinearRegSlope _slope;
	private int _cooldown;
	private readonly Queue<(decimal adx, decimal slope)> _previous = [];
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public AdxTesterStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pAdxLength = Param(nameof(AdxLength), 14).SetGreaterThanZero().SetDisplay("ADX Length", "ADX/DI period", "ADX");
		_pAdxKeyLevel = Param(nameof(AdxKeyLevel), 20).SetDisplay("ADX Key Level", "Minimum ADX level for trending", "ADX");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pMomentumLength = Param(nameof(MomentumLength), 20).SetDisplay("Momentum Length", "Momentum Length", "Strategy");
		_pIsMomentumExitEnabled = Param(nameof(IsMomentumExitEnabled), true).SetDisplay("Is Momentum Exit Enabled", "Is Momentum Exit Enabled", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Adx Length.</summary>
	public int AdxLength { get => _pAdxLength.Value; set => _pAdxLength.Value = value; }
	/// <summary>Adx Key Level.</summary>
	public int AdxKeyLevel { get => _pAdxKeyLevel.Value; set => _pAdxKeyLevel.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Momentum Length.</summary>
	public int MomentumLength { get => _pMomentumLength.Value; set => _pMomentumLength.Value = value; }
	/// <summary>Is Momentum Exit Enabled.</summary>
	public bool IsMomentumExitEnabled { get => _pIsMomentumExitEnabled.Value; set => _pIsMomentumExitEnabled.Value = value; }

	/// <inheritdoc/>
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => Security is null ? [] : [(Security, CandleType)];
	/// <inheritdoc/>
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_adx = null;
		_slope = null;
		_cooldown = 0;
		_previous.Clear();
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_adx = new AverageDirectionalIndex
		{
			Length = AdxLength
		};
		_slope = new LinearRegSlope
		{
			Length = MomentumLength
		};
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(CreateChartArea(), _adx);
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

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading() && (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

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
		var value = (AverageDirectionalIndexValue)_adx.Process(candle);
		var slope = CandleValue(_slope, candle);
		if (!_adx.IsFormed || !_slope.IsFormed || value.MovingAverage is not decimal adx)
			return;
		var previous = _previous.ToArray();
		_previous.Enqueue((adx, slope));
		if (_previous.Count > 2)
			_previous.Dequeue();
		if (previous.Length < 2)
			return;
		var peak = previous[1].slope > previous[0].slope && previous[1].slope > slope;
		var adxPeak = previous[1].adx > previous[0].adx && previous[1].adx > adx;
		var enter = adx > AdxKeyLevel && (peak && adx < previous[1].adx || adxPeak && previous[1].slope < 0m && slope > previous[1].slope);
		TradeSignals(enter, false, IsMomentumExitEnabled && peak || adx < AdxKeyLevel, false);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position > 0m && closeLong || Position < 0m && closeShort)
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
			return;
		}

		var direction = buy ? 1 : sell ? -1 : 0;
		if (!cooling && direction != 0 && Position == 0m)
		{
			ApplyTarget(direction * Volume);
			_cooldown = CooldownBars;
			return;
		}
	}
}
