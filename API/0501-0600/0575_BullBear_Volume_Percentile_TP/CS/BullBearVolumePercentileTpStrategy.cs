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

/// <summary>Trades normalized Bull/Bear power crossings with frozen ATR targets adjusted by inclusive volume and price ranks.</summary>
public class BullBearVolumePercentileTpStrategy : Strategy
{
	private readonly StrategyParam<int> _emaLength;
	private readonly StrategyParam<int> _zLength;
	private readonly StrategyParam<decimal> _zThreshold;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<int> _volumeLength;
	private readonly StrategyParam<int> _percentileLength;
	private readonly StrategyParam<decimal> _target1;
	private readonly StrategyParam<decimal> _target2;
	private readonly StrategyParam<decimal> _target3;
	private readonly StrategyParam<DataType> _candleType;
	private ExponentialMovingAverage _ema;
	private AverageTrueRange _atr;
	private StandardDeviation _powerDeviation;
	private SimpleMovingAverage _powerAverage, _volumeAverage;
	private PercentileWindow _volumeRank, _priceRank;
	private DateTime _lastTime;
	private decimal? _previousZ;
	private decimal[] _plannedDistances = [], _distances = [];
	private decimal _entryPrice, _entryVolume, _filledPosition;
	private int _stage;
	private Order _pending;

	/// <summary>Close EMA length for Bull/Bear power.</summary>
	public int EmaLength
	{
		get => _emaLength.Value;
		set => _emaLength.Value = value;
	}

	/// <summary>Population power mean and deviation window.</summary>
	public int ZLength
	{
		get => _zLength.Value;
		set => _zLength.Value = value;
	}

	/// <summary>Strict positive and negative Z-score crossing threshold.</summary>
	public decimal ZThreshold
	{
		get => _zThreshold.Value;
		set => _zThreshold.Value = value;
	}

	/// <summary>Wilder ATR length used to freeze target distances.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>Current-inclusive volume mean length.</summary>
	public int VolumeLength
	{
		get => _volumeLength.Value;
		set => _volumeLength.Value = value;
	}

	/// <summary>Current-inclusive price and volume rank window.</summary>
	public int PercentileLength
	{
		get => _percentileLength.Value;
		set => _percentileLength.Value = value;
	}

	/// <summary>First cumulative one-third target ATR multiplier.</summary>
	public decimal Target1
	{
		get => _target1.Value;
		set => _target1.Value = value;
	}

	/// <summary>Second cumulative two-thirds target ATR multiplier.</summary>
	public decimal Target2
	{
		get => _target2.Value;
		set => _target2.Value = value;
	}

	/// <summary>Final full-close target ATR multiplier.</summary>
	public decimal Target3
	{
		get => _target3.Value;
		set => _target3.Value = value;
	}

	/// <summary>Finished source interval; manual profit exits use bar closes.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Initializes the strategy parameters.</summary>
	public BullBearVolumePercentileTpStrategy()
	{
		_emaLength = Param<int>(nameof(EmaLength), 21).SetDisplay(nameof(EmaLength), "Close EMA length for Bull/Bear power.", "Parameters");
		_zLength = Param<int>(nameof(ZLength), 252).SetDisplay(nameof(ZLength), "Population power mean and deviation window.", "Parameters");
		_zThreshold = Param<decimal>(nameof(ZThreshold), 1.618m).SetDisplay(nameof(ZThreshold), "Strict positive and negative Z-score crossing threshold.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 20).SetDisplay(nameof(AtrLength), "Wilder ATR length used to freeze target distances.", "Parameters");
		_volumeLength = Param<int>(nameof(VolumeLength), 100).SetDisplay(nameof(VolumeLength), "Current-inclusive volume mean length.", "Parameters");
		_percentileLength = Param<int>(nameof(PercentileLength), 100).SetDisplay(nameof(PercentileLength), "Current-inclusive price and volume rank window.", "Parameters");
		_target1 = Param<decimal>(nameof(Target1), 1.618m).SetDisplay(nameof(Target1), "First cumulative one-third target ATR multiplier.", "Parameters");
		_target2 = Param<decimal>(nameof(Target2), 2.382m).SetDisplay(nameof(Target2), "Second cumulative two-thirds target ATR multiplier.", "Parameters");
		_target3 = Param<decimal>(nameof(Target3), 3.618m).SetDisplay(nameof(Target3), "Final full-close target ATR multiplier.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source interval; manual profit exits use bar closes.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var current = Position;
			if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition))
			{
				_entryPrice = trade.Trade.Price; _entryVolume = Math.Abs(current);
				_distances = _plannedDistances; _stage = 0;
			}
			else if (Math.Abs(current) > Math.Abs(_filledPosition))
			{
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
				_entryVolume = Math.Abs(current);
			}
			_filledPosition = current;
		};
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_ema = null; _atr = null; _powerDeviation = null; _powerAverage = _volumeAverage = null;
		_volumeRank = _priceRank = null; _lastTime = default; _previousZ = null;
		_plannedDistances = _distances = [];
		_entryPrice = _entryVolume = _filledPosition = 0m; _stage = 0; _pending = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (EmaLength < 1 || ZLength < 2 || ZThreshold <= 0m || AtrLength < 1 || VolumeLength < 1 || PercentileLength < 1
			|| Target1 <= 0m || Target2 <= Target1 || Target3 <= Target2
			|| CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("Positive formed windows, a positive threshold, ordered positive targets and a source timeframe are required.");
		_ema = new ExponentialMovingAverage { Length = EmaLength };
		_atr = new AverageTrueRange { Length = AtrLength };
		_powerDeviation = new StandardDeviation { Length = ZLength };
		_powerAverage = new SimpleMovingAverage { Length = ZLength };
		_volumeAverage = new SimpleMovingAverage { Length = VolumeLength };
		_volumeRank = new PercentileWindow(PercentileLength);
		_priceRank = new PercentileWindow(PercentileLength);
		base.OnStarted2(time);
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null) { DrawCandles(area, subscription); DrawIndicator(area, _ema); DrawOwnTrades(area); }
	}

	private static IIndicatorValue ProcessValue(IIndicator indicator, decimal input, DateTime time)
		=> indicator.Process(new DecimalIndicatorValue(indicator, input, time) { IsFinal = true });

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return;
		_lastTime = candle.OpenTime;
		var ema = ProcessValue(_ema, candle.ClosePrice, candle.OpenTime);
		var rangeValue = _atr.Process(new CandleIndicatorValue(_atr, candle));
		decimal? range = _atr.IsFormed ? rangeValue.GetValue<decimal>() : null;
		var volumeMean = ProcessValue(_volumeAverage, candle.TotalVolume, candle.OpenTime);
		var volumeRank = _volumeRank.Add(candle.TotalVolume);
		var priceRank = _priceRank.Add(candle.ClosePrice);
		decimal? z = null;
		if (_ema.IsFormed)
		{
			var power = candle.HighPrice + candle.LowPrice - 2m * ema.GetValue<decimal>();
			var mean = ProcessValue(_powerAverage, power, candle.OpenTime);
			var sd = ProcessValue(_powerDeviation, power, candle.OpenTime);
			if (_powerAverage.IsFormed && _powerDeviation.IsFormed && sd.GetValue<decimal>() > 0m) z = (power - mean.GetValue<decimal>()) / sd.GetValue<decimal>();
		}
		var before = _previousZ;
		_previousZ = z;
		if (!IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		var direction = before is decimal p && z is decimal current
			? p <= ZThreshold && current > ZThreshold ? 1 : p >= -ZThreshold && current < -ZThreshold ? -1 : 0
			: 0;
		if (direction != 0 && range is > 0m && _volumeAverage.IsFormed && volumeMean.GetValue<decimal>() > 0m
			&& volumeRank is decimal vr && priceRank is decimal pr)
		{
			var factor = candle.TotalVolume / volumeMean.GetValue<decimal>() * (0.5m + vr) * (0.5m + (direction > 0 ? 1m - pr : pr));
			if (factor > 0m)
			{
				_plannedDistances = [Target1 * range.Value * factor, Target2 * range.Value * factor, Target3 * range.Value * factor];
				MoveTo(direction * Volume);
				return;
			}
		}
		if (Position > 0m && before is >= 0m && z is < 0m || Position < 0m && before is <= 0m && z is > 0m)
		{
			MoveTo(0m);
			return;
		}
		if (Position == 0m || _distances.Length != 3) return;
		var gain = (candle.ClosePrice - _entryPrice) * Math.Sign(Position);
		var reached = _distances.Count(distance => gain >= distance);
		if (reached <= _stage) return;
		var step = Security.VolumeStep ?? 1m;
		var remaining = decimal.Floor(_entryVolume * (3 - reached) / 3m / step) * step;
		if (remaining < Math.Abs(Position))
		{
			_stage = reached;
			MoveTo(Math.Sign(Position) * remaining);
		}
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m) BuyMarket(change);
		else if (change < 0m) SellMarket(-change);
	}

	private sealed class PercentileWindow(int length)
	{
		private readonly Queue<decimal> _order = new();
		private readonly List<decimal> _sorted = new(length);

		public decimal? Add(decimal value)
		{
			if (_order.Count == length) _sorted.Remove(_order.Dequeue());
			var low = 0; var high = _sorted.Count;
			while (low < high)
			{
				var middle = low + (high - low) / 2;
				if (_sorted[middle] <= value) low = middle + 1;
				else high = middle;
			}
			_sorted.Insert(low, value);
			_order.Enqueue(value);
			return _order.Count == length ? (low + 1m) / length : null;
		}
	}
}
