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

/// <summary>Cnagda Fixed Swing Strategy</summary>
public class CnagdaFixedSwingStrategy : Strategy
{
	private readonly StrategyParam<bool> _isRsiMode;
	private readonly StrategyParam<int> _swingLookback;
	private readonly StrategyParam<decimal> _riskReward;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<int> _fastLength;
	private readonly StrategyParam<int> _slowLength;
	private readonly StrategyParam<int> _volumeLength;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private decimal _entryPrice, _filledPosition, _stopPrice, _targetPrice;
	private RelativeStrengthIndex _rsi;
	private ExponentialMovingAverage _fast;
	private IIndicator _slow;
	private SimpleMovingAverage _volume;
	private readonly Queue<(decimal high, decimal low)> _swings = new();
	private decimal? _previousFast, _previousSlow;
	private decimal _plannedStop;

	/// <summary>Initializes the strategy parameters.</summary>
	public CnagdaFixedSwingStrategy()
	{
		_isRsiMode = Param<bool>(nameof(IsRsiMode), true).SetDisplay(nameof(IsRsiMode), "Use RSI EMA crossings, otherwise HA close EMA/WMA crossings.", "Parameters");
		_swingLookback = Param<int>(nameof(SwingLookback), 10).SetDisplay(nameof(SwingLookback), "Raw-candle swing stop window.", "Parameters");
		_riskReward = Param<decimal>(nameof(RiskReward), 2m).SetDisplay(nameof(RiskReward), "Profit distance divided by actual entry risk.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "Wilder RSI on Heikin Ashi close.", "Parameters");
		_fastLength = Param<int>(nameof(FastLength), 5).SetDisplay(nameof(FastLength), "Fast EMA length.", "Parameters");
		_slowLength = Param<int>(nameof(SlowLength), 20).SetDisplay(nameof(SlowLength), "Slow RSI EMA or HA close WMA length.", "Parameters");
		_volumeLength = Param<int>(nameof(VolumeLength), 20).SetDisplay(nameof(VolumeLength), "Current-inclusive volume SMA.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var current = Position;
			if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition))
			{
				_entryPrice = trade.Trade.Price;
				ResetEntryLevels();
			}
			else if (Math.Abs(current) > Math.Abs(_filledPosition))
			{
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
				ResetEntryLevels();
			}
			_filledPosition = current;
		};
	}

	/// <summary>Use RSI EMA crossings, otherwise HA close EMA/WMA crossings.</summary>
	public bool IsRsiMode
	{
		get => _isRsiMode.Value;
		set => _isRsiMode.Value = value;
	}

	/// <summary>Raw-candle swing stop window.</summary>
	public int SwingLookback
	{
		get => _swingLookback.Value;
		set => _swingLookback.Value = value;
	}

	/// <summary>Profit distance divided by actual entry risk.</summary>
	public decimal RiskReward
	{
		get => _riskReward.Value;
		set => _riskReward.Value = value;
	}

	/// <summary>Wilder RSI on Heikin Ashi close.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>Fast EMA length.</summary>
	public int FastLength
	{
		get => _fastLength.Value;
		set => _fastLength.Value = value;
	}

	/// <summary>Slow RSI EMA or HA close WMA length.</summary>
	public int SlowLength
	{
		get => _slowLength.Value;
		set => _slowLength.Value = value;
	}

	/// <summary>Current-inclusive volume SMA.</summary>
	public int VolumeLength
	{
		get => _volumeLength.Value;
		set => _volumeLength.Value = value;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_entryPrice = _filledPosition = _stopPrice = _targetPrice = 0m;
		_rsi = null; _fast = null; _slow = null; _volume = null; _swings.Clear(); _previousFast = _previousSlow = null; _plannedStop = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || SwingLookback < 1 || RiskReward <= 0m || RsiLength < 1 || FastLength < 1 || SlowLength <= FastLength || VolumeLength < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_rsi = new() { Length = RsiLength }; _fast = new() { Length = FastLength };
		_slow = IsRsiMode ? new ExponentialMovingAverage { Length = SlowLength } : new WeightedMovingAverage { Length = SlowLength };
		_volume = new() { Length = VolumeLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var haClose = (candle.OpenPrice + candle.HighPrice + candle.LowPrice + candle.ClosePrice) / 4m;
		var rsi = Read(_rsi, haClose, candle.OpenTime); var volume = Read(_volume, candle.TotalVolume, candle.OpenTime);
		var source = IsRsiMode ? rsi : haClose; decimal? fast = null, slow = null;
		if (source is decimal input) { fast = Read(_fast, input, candle.OpenTime); slow = Read(_slow, input, candle.OpenTime); }
		var pf = _previousFast; var pl = _previousSlow; _previousFast = fast; _previousSlow = slow;
		_swings.Enqueue((candle.HighPrice, candle.LowPrice)); while (_swings.Count > SwingLookback) _swings.Dequeue();
		if (!CanTrade()) return;
		if (Position != 0m)
		{
			if (Position > 0m ? candle.LowPrice <= _stopPrice || candle.HighPrice >= _targetPrice : candle.HighPrice >= _stopPrice || candle.LowPrice <= _targetPrice) MoveTo(0m);
			return;
		}
		if (_swings.Count != SwingLookback || fast is not decimal f || slow is not decimal l || pf is not decimal previousFast || pl is not decimal previousSlow
			|| IsRsiMode && (volume is null || candle.TotalVolume <= volume)) return;
		if (previousFast <= previousSlow && f > l) { _plannedStop = _swings.Min(v => v.low); MoveTo(Volume); }
		else if (previousFast >= previousSlow && f < l) { _plannedStop = _swings.Max(v => v.high); MoveTo(-Volume); }
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed ? result.GetValue<decimal>() : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private void ResetEntryLevels()
	{
		var side = Math.Sign(Position); _stopPrice = _plannedStop;
		_targetPrice = _entryPrice + side * RiskReward * Math.Max(0m, side * (_entryPrice - _plannedStop));
	}

}
