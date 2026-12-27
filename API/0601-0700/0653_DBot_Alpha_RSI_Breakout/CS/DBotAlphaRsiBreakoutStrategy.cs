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

/// <summary>Alpha RSI Breakout Strategy with finalized data and explicit inputs.</summary>
public class DBotAlphaRsiBreakoutStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _smaLength;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<decimal> _entryRsi;
	private readonly StrategyParam<decimal> _stopRsi;
	private readonly StrategyParam<decimal> _takeProfitRsi;
	private readonly StrategyParam<decimal> _trailPercent;
	private readonly StrategyParam<bool> _isTrailingEnabled;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _sma;
	private RelativeStrengthIndex _rsi;
	private decimal? _previousRsi;
	private decimal _entryPrice, _filledPosition, _extreme;
	private bool _armed;

	/// <summary>Initializes the strategy parameters.</summary>
	public DBotAlphaRsiBreakoutStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_smaLength = Param<int>(nameof(SmaLength), 200).SetDisplay(nameof(SmaLength), "SmaLength calculation length.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "RsiLength calculation length.", "Parameters");
		_entryRsi = Param<decimal>(nameof(EntryRsi), 60m).SetDisplay(nameof(EntryRsi), "EntryRsi threshold.", "Parameters");
		_stopRsi = Param<decimal>(nameof(StopRsi), 40m).SetDisplay(nameof(StopRsi), "StopRsi threshold.", "Parameters");
		_takeProfitRsi = Param<decimal>(nameof(TakeProfitRsi), 75m).SetDisplay(nameof(TakeProfitRsi), "TakeProfitRsi threshold.", "Parameters");
		_trailPercent = Param<decimal>(nameof(TrailPercent), 1m).SetDisplay(nameof(TrailPercent), "TrailPercent threshold.", "Parameters");
		_isTrailingEnabled = Param<bool>(nameof(IsTrailingEnabled), true).SetDisplay(nameof(IsTrailingEnabled), "IsTrailingEnabled switch.", "Parameters");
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

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>SmaLength calculation length.</summary>
	public int SmaLength
	{
		get => _smaLength.Value;
		set => _smaLength.Value = value;
	}

	/// <summary>RsiLength calculation length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>EntryRsi threshold.</summary>
	public decimal EntryRsi
	{
		get => _entryRsi.Value;
		set => _entryRsi.Value = value;
	}

	/// <summary>StopRsi threshold.</summary>
	public decimal StopRsi
	{
		get => _stopRsi.Value;
		set => _stopRsi.Value = value;
	}

	/// <summary>TakeProfitRsi threshold.</summary>
	public decimal TakeProfitRsi
	{
		get => _takeProfitRsi.Value;
		set => _takeProfitRsi.Value = value;
	}

	/// <summary>TrailPercent threshold.</summary>
	public decimal TrailPercent
	{
		get => _trailPercent.Value;
		set => _trailPercent.Value = value;
	}

	/// <summary>IsTrailingEnabled switch.</summary>
	public bool IsTrailingEnabled
	{
		get => _isTrailingEnabled.Value;
		set => _isTrailingEnabled.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousRsi = null; _entryPrice = _filledPosition = _extreme = 0m; _armed = false;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || SmaLength < 1 || RsiLength < 1 || EntryRsi <= 0m || EntryRsi >= 100m || TrailPercent <= 0m || TrailPercent >= 100m || !(0m <= StopRsi && StopRsi < EntryRsi && EntryRsi < TakeProfitRsi && TakeProfitRsi <= 100m))
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_sma = new SimpleMovingAverage { Length = SmaLength }; _rsi = new RelativeStrengthIndex { Length = RsiLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _sma);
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
		var average = Read(_sma, candle.ClosePrice, candle.OpenTime); var rsi = Read(_rsi, candle.ClosePrice, candle.OpenTime);
		var previous = _previousRsi; _previousRsi = rsi;
		if (average is not decimal sma || rsi is not decimal r || !CanTrade()) return;
		if (Position != 0m)
		{
			_extreme = Math.Max(_extreme, candle.ClosePrice);
			if (r >= TakeProfitRsi) _armed = true;
			if (r < StopRsi || !IsTrailingEnabled && r >= TakeProfitRsi || IsTrailingEnabled && _armed && candle.ClosePrice <= _extreme * (1m - TrailPercent / 100m)) MoveTo(0m);
			return;
		}
		if (previous <= EntryRsi && r > EntryRsi && candle.ClosePrice > sma) MoveTo(Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed && !result.IsEmpty ? result.GetValue<decimal>() : null;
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
		_extreme = _entryPrice; _armed = false;
	}

}
