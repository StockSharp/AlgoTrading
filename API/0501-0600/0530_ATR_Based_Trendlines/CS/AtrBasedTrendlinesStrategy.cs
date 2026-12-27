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

/// <summary>ATR Based Trendlines strategy.</summary>
public class AtrBasedTrendlinesStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pLookbackLength;
	private readonly StrategyParam<decimal> _pAtrPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<bool> _pIsWicksEnabled;
	private readonly StrategyParam<int> _pPivotLength;
	private readonly Queue<(int index, decimal high, decimal low, decimal? atr)> _pivots = new();
	private decimal? _resistance, _support, _previousClose;
	private decimal _resistanceSlope, _supportSlope;
	private int _resistanceIndex, _supportIndex, _resistanceConfirmed, _supportConfirmed;
	private AverageTrueRange _atr;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AtrBasedTrendlinesStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pLookbackLength = Param(nameof(LookbackLength), 30).SetGreaterThanZero()
			.SetDisplay("Lookback", "Lookback length for pivots", "General");
		_pAtrPercent = Param(nameof(AtrPercent), 1m).SetDisplay("ATR Percent", "ATR target percentage", "General");
		_pCooldownBars = Param(nameof(CooldownBars), 350).SetDisplay("Cooldown Bars", "Bars between trades", "Trading");
		_pIsWicksEnabled = Param(nameof(IsWicksEnabled), true).SetDisplay("Is Wicks Enabled", "Is Wicks Enabled", "Strategy");
		_pPivotLength = Param(nameof(PivotLength), 3).SetDisplay("Pivot Length", "Pivot Length", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Lookback Length.</summary>
	public int LookbackLength
	{
		get => _pLookbackLength.Value;
		set => _pLookbackLength.Value = value;
	}

	/// <summary>Atr Percent.</summary>
	public decimal AtrPercent
	{
		get => _pAtrPercent.Value;
		set => _pAtrPercent.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Is Wicks Enabled.</summary>
	public bool IsWicksEnabled
	{
		get => _pIsWicksEnabled.Value;
		set => _pIsWicksEnabled.Value = value;
	}

	/// <summary>Pivot Length.</summary>
	public int PivotLength
	{
		get => _pPivotLength.Value;
		set => _pPivotLength.Value = value;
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
		_pivots.Clear();
		_resistance = _support = _previousClose = null;
		_resistanceSlope = _supportSlope = 0m;
		_resistanceIndex = _supportIndex = 0;
		_resistanceConfirmed = _supportConfirmed = -1;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_atr = new AverageTrueRange { Length = LookbackLength };
		if (PivotLength < 1 || AtrPercent <= 0m)
			throw new InvalidOperationException("A positive pivot radius and ATR slope multiplier are required.");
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
		var previousClose = _previousClose;
		_previousClose = candle.ClosePrice;
		var high = IsWicksEnabled ? candle.HighPrice : Math.Max(candle.OpenPrice, candle.ClosePrice);
		var low = IsWicksEnabled ? candle.LowPrice : Math.Min(candle.OpenPrice, candle.ClosePrice);
		_pivots.Enqueue((_barIndex, high, low, _atr.IsFormed ? atr : null));
		if (_pivots.Count > PivotLength * 2 + 1)
			_pivots.Dequeue();
		if (_pivots.Count == PivotLength * 2 + 1)
		{
			var window = _pivots.ToArray();
			var pivot = window[PivotLength];
			if (pivot.atr is decimal distance)
			{
				var around = window.Where((_, index) => index != PivotLength).ToArray();
				if (around.All(bar => pivot.high > bar.high))
				{
					_resistance = pivot.high;
					_resistanceSlope = distance * AtrPercent / LookbackLength;
					_resistanceIndex = pivot.index;
					_resistanceConfirmed = _barIndex;
				}
				if (around.All(bar => pivot.low < bar.low))
				{
					_support = pivot.low;
					_supportSlope = distance * AtrPercent / LookbackLength;
					_supportIndex = pivot.index;
					_supportConfirmed = _barIndex;
				}
			}
		}
		if (!_atr.IsFormed)
			return;

		var isBuy = _resistance is not null && _barIndex > _resistanceConfirmed && previousClose <= _resistance - _resistanceSlope * (_barIndex - 1 - _resistanceIndex) && candle.ClosePrice > _resistance - _resistanceSlope * (_barIndex - _resistanceIndex);
		var isSell = _support is not null && _barIndex > _supportConfirmed && previousClose >= _support + _supportSlope * (_barIndex - 1 - _supportIndex) && candle.ClosePrice < _support + _supportSlope * (_barIndex - _supportIndex);
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (false || expired || isSell))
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
