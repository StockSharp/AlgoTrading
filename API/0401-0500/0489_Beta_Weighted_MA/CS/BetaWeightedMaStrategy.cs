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

/// <summary>Beta Weighted MA strategy.</summary>
public class BetaWeightedMaStrategy : Strategy
{
	private readonly StrategyParam<int> _pLength;
	private readonly StrategyParam<decimal> _pAlpha;
	private readonly StrategyParam<decimal> _pBeta;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly Queue<decimal> _prices = new();
	private decimal[] _weights;
	private decimal? _previousPrice;
	private decimal? _previousAverage;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BetaWeightedMaStrategy()
	{
		_pLength = Param(nameof(Length), 50).SetDisplay("BWMA Length", "Number of periods for Beta Weighted MA", "Parameters")

			.SetOptimize(10, 100, 10);
		_pAlpha = Param(nameof(Alpha), 3m).SetDisplay("Alpha (+Lag)", "Alpha parameter for Beta weighting", "Parameters")

			.SetOptimize(1m, 10m, 1m);
		_pBeta = Param(nameof(Beta), 3m).SetDisplay("Beta (-Lag)", "Beta parameter for Beta weighting", "Parameters")

			.SetOptimize(1m, 10m, 1m);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pCooldownBars = Param(nameof(CooldownBars), 10).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Length.</summary>
	public int Length
	{
		get => _pLength.Value;
		set => _pLength.Value = value;
	}

	/// <summary>Alpha.</summary>
	public decimal Alpha
	{
		get => _pAlpha.Value;
		set => _pAlpha.Value = value;
	}

	/// <summary>Beta.</summary>
	public decimal Beta
	{
		get => _pBeta.Value;
		set => _pBeta.Value = value;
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
		_prices.Clear();
		_previousPrice = _previousAverage = null;
		_weights = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (Length < 2 || Alpha <= 0m || Beta <= 0m)
			throw new InvalidOperationException("A length of at least two and positive beta shape parameters are required.");
		var logs = Enumerable.Range(0, Length).Select(index =>
		{
			var x = (index + .5d) / Length;
			return ((double)Alpha - 1d) * Math.Log(x) + ((double)Beta - 1d) * Math.Log(1d - x);
		}).ToArray();
		var largest = logs.Max();
		_weights = logs.Select(value => (decimal)Math.Exp(value - largest)).ToArray();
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
		_prices.Enqueue(candle.ClosePrice);
		if (_prices.Count > Length)
			_prices.Dequeue();
		if (_prices.Count < Length)
			return;
		var average = _prices.Reverse().Select((price, index) => price * _weights[index]).Sum() / _weights.Sum();
		var previousPrice = _previousPrice;
		var previousAverage = _previousAverage;
		_previousPrice = candle.ClosePrice;
		_previousAverage = average;
		if (previousPrice is null)
			return;
		var isBuy = previousPrice <= previousAverage && candle.ClosePrice > average;
		var isSell = previousPrice >= previousAverage && candle.ClosePrice < average;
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
