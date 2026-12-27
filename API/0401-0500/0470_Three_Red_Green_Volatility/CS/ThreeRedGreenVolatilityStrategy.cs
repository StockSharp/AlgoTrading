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

/// <summary>Three Red Green Volatility strategy.</summary>
public class ThreeRedGreenVolatilityStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pMaxTradeDuration;
	private readonly StrategyParam<int> _pAtrPeriod;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<bool> _pIsGreenExitEnabled;
	private AverageTrueRange _atr;
	private SimpleMovingAverage _atrAverage;
	private int _red, _green;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ThreeRedGreenVolatilityStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pMaxTradeDuration = Param(nameof(MaxTradeDuration), 20).SetGreaterThanZero()
			.SetDisplay("Max Hold Bars", "Maximum bars in position", "Trading");
		_pAtrPeriod = Param(nameof(AtrPeriod), 14).SetDisplay("ATR Period", "Zero disables the ATR filter", "Indicators");
		_pCooldownBars = Param(nameof(CooldownBars), 12).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		_pIsGreenExitEnabled = Param(nameof(IsGreenExitEnabled), true).SetDisplay("Is Green Exit Enabled", "Is Green Exit Enabled", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Max Trade Duration.</summary>
	public int MaxTradeDuration
	{
		get => _pMaxTradeDuration.Value;
		set => _pMaxTradeDuration.Value = value;
	}

	/// <summary>Atr Period.</summary>
	public int AtrPeriod
	{
		get => _pAtrPeriod.Value;
		set => _pAtrPeriod.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Is Green Exit Enabled.</summary>
	public bool IsGreenExitEnabled
	{
		get => _pIsGreenExitEnabled.Value;
		set => _pIsGreenExitEnabled.Value = value;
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
		_cooldown = 0;
		_barIndex = -1;
		_entryIndex = -1;
		_peak = 0m;
		_red = _green = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (AtrPeriod < 0 || MaxTradeDuration < 1)
			throw new InvalidOperationException("The ATR period cannot be negative and the holding period must be positive.");
		_atr = new AverageTrueRange { Length = Math.Max(1, AtrPeriod) };
		_atrAverage = new SimpleMovingAverage { Length = 30 };
		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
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
		_barIndex++;
		_red = candle.ClosePrice < candle.OpenPrice ? _red + 1 : 0;
		_green = candle.ClosePrice > candle.OpenPrice ? _green + 1 : 0;
		var atr = CandleValue(_atr, candle);
		var average = _atr.IsFormed ? NumberValue(_atrAverage, atr, candle.OpenTime) : 0m;
		if (AtrPeriod > 0 && !_atrAverage.IsFormed)
			return;
		var isBuy = _red >= 3 && (AtrPeriod == 0 || atr > average);
		var isSell = false;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = _entryIndex >= 0 && _barIndex - _entryIndex >= MaxTradeDuration;
		decimal? target = null;
		if (Position > 0m && (IsGreenExitEnabled && _green >= 3 || expired || isSell))
			target = 0m;
		if (Position < 0m && (false || expired || isBuy))
			target = 0m;
		if (canEnter)
		{
			if (isBuy && Position <= 0m)
				target = Volume;
			else if (isSell && Position >= 0m)
				target = -Volume;
		}
		if (target is decimal next && next != Position)
		{
			ApplyTarget(next);
			if (next != 0m)
			{
				_entryIndex = _barIndex;
				_peak = candle.ClosePrice;

			}
			_cooldown = CooldownBars;
		}
	}

}
