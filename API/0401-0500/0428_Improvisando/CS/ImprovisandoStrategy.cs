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
/// <summary>Improvisando strategy.</summary>
public class ImprovisandoStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pEmaLength;
	private readonly StrategyParam<int> _pRsiLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<bool> _pIsLongEnabled;
	private readonly StrategyParam<bool> _pIsShortEnabled;
	private ExponentialMovingAverage _ema;
	private RelativeStrengthIndex _rsi;
	private int _cooldown;
	private decimal? _previousRsi;
	private DateTime _lastTime;
	private Order _pendingOrder;
	/// <summary>Initializes the strategy parameters.</summary>
	public ImprovisandoStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle type", "Candle type for strategy calculation.", "General");
		_pEmaLength = Param(nameof(EmaLength), 10).SetGreaterThanZero().SetDisplay("EMA Length", "EMA period", "Moving Averages");
		_pRsiLength = Param(nameof(RsiLength), 14).SetGreaterThanZero().SetDisplay("RSI Length", "RSI period", "RSI");
		_pCooldownBars = Param(nameof(CooldownBars), 15).SetDisplay("Cooldown Bars", "Bars to wait between trades", "Risk");
		_pIsLongEnabled = Param(nameof(IsLongEnabled), true).SetDisplay("Is Long Enabled", "Is Long Enabled", "Strategy");
		_pIsShortEnabled = Param(nameof(IsShortEnabled), true).SetDisplay("Is Short Enabled", "Is Short Enabled", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType { get => _pCandleType.Value; set => _pCandleType.Value = value; }
	/// <summary>Ema Length.</summary>
	public int EmaLength { get => _pEmaLength.Value; set => _pEmaLength.Value = value; }
	/// <summary>Rsi Length.</summary>
	public int RsiLength { get => _pRsiLength.Value; set => _pRsiLength.Value = value; }
	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars { get => _pCooldownBars.Value; set => _pCooldownBars.Value = value; }
	/// <summary>Is Long Enabled.</summary>
	public bool IsLongEnabled { get => _pIsLongEnabled.Value; set => _pIsLongEnabled.Value = value; }
	/// <summary>Is Short Enabled.</summary>
	public bool IsShortEnabled { get => _pIsShortEnabled.Value; set => _pIsShortEnabled.Value = value; }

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
		_ema = null;
		_rsi = null;
		_cooldown = 0;
		_previousRsi = null;
	}

	/// <inheritdoc/>
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_ema = new ExponentialMovingAverage
		{
			Length = EmaLength
		};
		_rsi = new RelativeStrengthIndex
		{
			Length = RsiLength
		};
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _ema);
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
		var ema = CandleValue(_ema, candle);
		var rsi = CandleValue(_rsi, candle);
		var previous = _previousRsi;
		if (_rsi.IsFormed)
			_previousRsi = rsi;
		if (!_ema.IsFormed || !_rsi.IsFormed || previous is not decimal prior)
			return;
		var bullish = candle.ClosePrice > ema && rsi > 50m && prior <= 50m;
		var bearish = candle.ClosePrice < ema && rsi < 50m && prior >= 50m;
		TradeSignals(IsLongEnabled && bullish, IsShortEnabled && bearish, bearish, bullish);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		var direction = buy ? 1 : sell ? -1 : 0;
		if (!cooling && direction != 0 && Math.Sign(Position) != direction)
		{
			ApplyTarget(direction * Volume);
			_cooldown = CooldownBars;
			return;
		}

		if (Position > 0m && closeLong || Position < 0m && closeShort)
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
		}
	}
}
