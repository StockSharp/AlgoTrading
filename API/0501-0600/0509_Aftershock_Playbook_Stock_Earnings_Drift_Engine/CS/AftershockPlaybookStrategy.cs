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

/// <summary>Aftershock Playbook Stock Earnings Drift Engine strategy.</summary>
public class AftershockPlaybookStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pAtrMultiplier;
	private readonly StrategyParam<int> _pAtrLength;
	private readonly StrategyParam<decimal> _pSurpriseThreshold;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pCooldownBars;
	private AverageTrueRange _atr;
	private decimal? _previous;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AftershockPlaybookStrategy()
	{
		_pAtrMultiplier = Param(nameof(AtrMultiplier), 1.0m).SetDisplay("ATR Multiplier", "ATR multiplier for the adverse-move exit threshold", "Strategy");
		_pAtrLength = Param(nameof(AtrLength), 14).SetGreaterThanZero()
			.SetDisplay("ATR Length", "ATR lookback period", "Strategy");
		_pSurpriseThreshold = Param(nameof(SurpriseThreshold), 1.0m).SetDisplay("Surprise Threshold", "ATR multiplier for detecting surprise moves", "Strategy");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Atr Multiplier.</summary>
	public decimal AtrMultiplier
	{
		get => _pAtrMultiplier.Value;
		set => _pAtrMultiplier.Value = value;
	}

	/// <summary>Atr Length.</summary>
	public int AtrLength
	{
		get => _pAtrLength.Value;
		set => _pAtrLength.Value = value;
	}

	/// <summary>Surprise Threshold.</summary>
	public decimal SurpriseThreshold
	{
		get => _pSurpriseThreshold.Value;
		set => _pSurpriseThreshold.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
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
		_previous = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_atr = new AverageTrueRange { Length = AtrLength };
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_barIndex++;
		var atr = CandleValue(_atr, candle);
		var change = candle.ClosePrice - _previous;
		_previous = candle.ClosePrice;
		if (!_atr.IsFormed || change is null)
			return;
		var isBuy = change > atr * SurpriseThreshold;
		var isSell = change < -atr * SurpriseThreshold;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade || !canEnter)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (change < -atr * AtrMultiplier || expired || isSell))
			target = 0m;
		if (Position < 0m && (change > atr * AtrMultiplier || expired || isBuy))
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
