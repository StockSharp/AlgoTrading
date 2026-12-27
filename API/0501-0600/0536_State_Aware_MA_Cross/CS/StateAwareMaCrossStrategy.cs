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

/// <summary>State Aware MA Cross strategy.</summary>
public class StateAwareMaCrossStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pFastLength;
	private readonly StrategyParam<int> _pSlowLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<int> _pBaseLength;
	private readonly StrategyParam<int> _pRetraceFastLength;
	private readonly StrategyParam<int> _pRetraceSlowLength;
	private readonly StrategyParam<int> _pCounterFastLength;
	private readonly StrategyParam<int> _pCounterSlowLength;
	private readonly StrategyParam<int> _pBearFastLength;
	private readonly StrategyParam<int> _pBearSlowLength;
	private readonly StrategyParam<int> _pSlopeLookback;
	private ExponentialMovingAverage _basis;
	private ExponentialMovingAverage[] _fast, _slow;
	private readonly Queue<decimal> _basisValues = new();
	private decimal?[] _previousDifference;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public StateAwareMaCrossStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pFastLength = Param(nameof(FastLength), 15).SetGreaterThanZero()
			.SetDisplay("Fast EMA", "Fast EMA period", "Indicators");
		_pSlowLength = Param(nameof(SlowLength), 45).SetGreaterThanZero()
			.SetDisplay("Slow EMA", "Slow EMA period", "Indicators");
		_pCooldownBars = Param(nameof(CooldownBars), 350).SetDisplay("Cooldown Bars", "Bars between trades", "Trading");
		_pBaseLength = Param(nameof(BaseLength), 100).SetDisplay("Base Length", "Base Length", "Strategy");
		_pRetraceFastLength = Param(nameof(RetraceFastLength), 10).SetDisplay("Retrace Fast Length", "Retrace Fast Length", "Strategy");
		_pRetraceSlowLength = Param(nameof(RetraceSlowLength), 30).SetDisplay("Retrace Slow Length", "Retrace Slow Length", "Strategy");
		_pCounterFastLength = Param(nameof(CounterFastLength), 20).SetDisplay("Counter Fast Length", "Counter Fast Length", "Strategy");
		_pCounterSlowLength = Param(nameof(CounterSlowLength), 60).SetDisplay("Counter Slow Length", "Counter Slow Length", "Strategy");
		_pBearFastLength = Param(nameof(BearFastLength), 30).SetDisplay("Bear Fast Length", "Bear Fast Length", "Strategy");
		_pBearSlowLength = Param(nameof(BearSlowLength), 90).SetDisplay("Bear Slow Length", "Bear Slow Length", "Strategy");
		_pSlopeLookback = Param(nameof(SlopeLookback), 5).SetGreaterThanZero().SetDisplay("Slope Lookback", "Base EMA slope lookback in bars", "Indicators");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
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

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Base Length.</summary>
	public int BaseLength
	{
		get => _pBaseLength.Value;
		set => _pBaseLength.Value = value;
	}

	/// <summary>Retrace Fast Length.</summary>
	public int RetraceFastLength
	{
		get => _pRetraceFastLength.Value;
		set => _pRetraceFastLength.Value = value;
	}

	/// <summary>Retrace Slow Length.</summary>
	public int RetraceSlowLength
	{
		get => _pRetraceSlowLength.Value;
		set => _pRetraceSlowLength.Value = value;
	}

	/// <summary>Counter Fast Length.</summary>
	public int CounterFastLength
	{
		get => _pCounterFastLength.Value;
		set => _pCounterFastLength.Value = value;
	}

	/// <summary>Counter Slow Length.</summary>
	public int CounterSlowLength
	{
		get => _pCounterSlowLength.Value;
		set => _pCounterSlowLength.Value = value;
	}

	/// <summary>Bear Fast Length.</summary>
	public int BearFastLength
	{
		get => _pBearFastLength.Value;
		set => _pBearFastLength.Value = value;
	}

	/// <summary>Bear Slow Length.</summary>
	public int BearSlowLength
	{
		get => _pBearSlowLength.Value;
		set => _pBearSlowLength.Value = value;
	}

	/// <summary>Slope Lookback.</summary>
	public int SlopeLookback
	{
		get => _pSlopeLookback.Value;
		set => _pSlopeLookback.Value = value;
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
		_basisValues.Clear();
		_previousDifference = new decimal?[4];
		_fast = _slow = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_basis = new ExponentialMovingAverage { Length = BaseLength };
		_fast = new[] { FastLength, RetraceFastLength, CounterFastLength, BearFastLength }.Select(length => new ExponentialMovingAverage { Length = length }).ToArray();
		_slow = new[] { SlowLength, RetraceSlowLength, CounterSlowLength, BearSlowLength }.Select(length => new ExponentialMovingAverage { Length = length }).ToArray();
		if (SlopeLookback < 1)
			throw new InvalidOperationException("A positive slope lookback is required.");
		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _basis);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_barIndex++;
		var basis = CandleValue(_basis, candle);
		decimal? previousBasis = null;
		if (_basis.IsFormed)
		{
			_basisValues.Enqueue(basis);
			if (_basisValues.Count > SlopeLookback)
				previousBasis = _basisValues.Dequeue();
		}
		var differences = new decimal[4];
		var previous = _previousDifference.ToArray();
		for (var index = 0; index < 4; index++)
		{
			differences[index] = CandleValue(_fast[index], candle) - CandleValue(_slow[index], candle);
			_previousDifference[index] = _fast[index].IsFormed && _slow[index].IsFormed ? differences[index] : null;
		}
		if (previousBasis is null)
			return;
		var regime = basis > previousBasis ? candle.ClosePrice >= basis ? 0 : 1 : candle.ClosePrice >= basis ? 2 : 3;
		if (previous[regime] is null)
			return;
		var isBuy = previous[regime] <= 0m && differences[regime] > 0m;
		var isSell = false;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (previous[regime] >= 0m && differences[regime] < 0m || expired || isSell))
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
