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

/// <summary>Three Down Three Up strategy.</summary>
public class ThreeDownThreeUpStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pBuyTrigger;
	private readonly StrategyParam<int> _pSellTrigger;
	private readonly StrategyParam<int> _pEmaLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<bool> _pIsEmaFilterEnabled;
	private ExponentialMovingAverage _indicator;
	private int _cooldown;
	private decimal? _previous;
	private int _down;
	private int _up;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ThreeDownThreeUpStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pBuyTrigger = Param(nameof(BuyTrigger), 3).SetGreaterThanZero()
			.SetDisplay("Buy Trigger", "Consecutive down closes for entry", "Trading");
		_pSellTrigger = Param(nameof(SellTrigger), 3).SetGreaterThanZero()
			.SetDisplay("Sell Trigger", "Consecutive up closes for exit", "Trading");
		_pEmaLength = Param(nameof(EmaLength), 200).SetGreaterThanZero()
			.SetDisplay("EMA Length", "EMA trend filter period", "Indicators");
		_pCooldownBars = Param(nameof(CooldownBars), 12).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		_pIsEmaFilterEnabled = Param(nameof(IsEmaFilterEnabled), true).SetDisplay("EMA Filter", "Require close above the formed EMA for new entries", "Trading");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Buy Trigger.</summary>
	public int BuyTrigger
	{
		get => _pBuyTrigger.Value;
		set => _pBuyTrigger.Value = value;
	}

	/// <summary>Sell Trigger.</summary>
	public int SellTrigger
	{
		get => _pSellTrigger.Value;
		set => _pSellTrigger.Value = value;
	}

	/// <summary>Ema Length.</summary>
	public int EmaLength
	{
		get => _pEmaLength.Value;
		set => _pEmaLength.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Is Ema Filter Enabled.</summary>
	public bool IsEmaFilterEnabled
	{
		get => _pIsEmaFilterEnabled.Value;
		set => _pIsEmaFilterEnabled.Value = value;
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
		_indicator = null;
		_cooldown = 0;		_previous = null;
		_down = 0;
		_up = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (EmaLength < 1 || CooldownBars < 0 || BuyTrigger < 1 || SellTrigger < 1)
			throw new InvalidOperationException("Invalid indicator, entry, exit, or cooldown parameters.");
		_indicator = new ExponentialMovingAverage { Length = EmaLength };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _indicator);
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
		var value = CandleValue(_indicator, candle);
		if (_previous is decimal previous)
		{
			_down = candle.ClosePrice < previous ? _down + 1 : 0;
			_up = candle.ClosePrice > previous ? _up + 1 : 0;
		}
		_previous = candle.ClosePrice;
		if (IsEmaFilterEnabled && !_indicator.IsFormed)
			return;
		var canEnter = _cooldown == 0;
		if (_cooldown > 0)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position > 0m && (_up >= SellTrigger))
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
		}
		else if (Position == 0m && canEnter && (_down >= BuyTrigger && (!IsEmaFilterEnabled || candle.ClosePrice > value)))
		{
			ApplyTarget(Volume);
			_cooldown = CooldownBars;
		}
	}

}
