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

/// <summary>Commitment of Trader R Strategy</summary>
public class CommitmentOfTraderRStrategy : Strategy
{
	private readonly StrategyParam<int> _williamsPeriod;
	private readonly StrategyParam<decimal> _upperThreshold;
	private readonly StrategyParam<decimal> _lowerThreshold;
	private readonly StrategyParam<bool> _smaEnabled;
	private readonly StrategyParam<int> _smaLength;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private SimpleMovingAverage _average;
	private readonly Queue<(decimal high, decimal low)> _prices = new();

	/// <summary>Initializes the strategy parameters.</summary>
	public CommitmentOfTraderRStrategy()
	{
		_williamsPeriod = Param<int>(nameof(WilliamsPeriod), 252).SetDisplay(nameof(WilliamsPeriod), "Rolling high-low window for Williams percent R.", "Parameters");
		_upperThreshold = Param<decimal>(nameof(UpperThreshold), -10m).SetDisplay(nameof(UpperThreshold), "Long zone boundary.", "Parameters");
		_lowerThreshold = Param<decimal>(nameof(LowerThreshold), -90m).SetDisplay(nameof(LowerThreshold), "Short zone boundary.", "Parameters");
		_smaEnabled = Param<bool>("SmaEnabled", true).SetDisplay("SmaEnabled", "Require price confirmation from SMA.", "Parameters");
		_smaLength = Param<int>(nameof(SmaLength), 200).SetDisplay(nameof(SmaLength), "Close SMA filter window.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Rolling high-low window for Williams percent R.</summary>
	public int WilliamsPeriod
	{
		get => _williamsPeriod.Value;
		set => _williamsPeriod.Value = value;
	}

	/// <summary>Long zone boundary.</summary>
	public decimal UpperThreshold
	{
		get => _upperThreshold.Value;
		set => _upperThreshold.Value = value;
	}

	/// <summary>Short zone boundary.</summary>
	public decimal LowerThreshold
	{
		get => _lowerThreshold.Value;
		set => _lowerThreshold.Value = value;
	}

	/// <summary>Require price confirmation from SMA.</summary>
	public bool IsSmaEnabled
	{
		get => _smaEnabled.Value;
		set => _smaEnabled.Value = value;
	}

	/// <summary>Close SMA filter window.</summary>
	public int SmaLength
	{
		get => _smaLength.Value;
		set => _smaLength.Value = value;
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
		_average = null; _prices.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || WilliamsPeriod < 2 || SmaLength < 1 || LowerThreshold < -100m || UpperThreshold > 0m || LowerThreshold >= UpperThreshold)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_average = new() { Length = SmaLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _average);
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
		var average = Read(_average, candle.ClosePrice, candle.OpenTime);
		_prices.Enqueue((candle.HighPrice, candle.LowPrice)); while (_prices.Count > WilliamsPeriod) _prices.Dequeue();
		if (!CanTrade() || _prices.Count != WilliamsPeriod || IsSmaEnabled && average is null) return;
		var high = _prices.Max(v => v.high); var low = _prices.Min(v => v.low); if (high == low) return;
		var r = -100m * (high - candle.ClosePrice) / (high - low);
		if (Position > 0m && r < UpperThreshold || Position < 0m && r > LowerThreshold) { MoveTo(0m); return; }
		if (r > UpperThreshold && (!IsSmaEnabled || candle.ClosePrice > average)) MoveTo(Volume);
		else if (r < LowerThreshold && (!IsSmaEnabled || candle.ClosePrice < average)) MoveTo(-Volume);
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

}
