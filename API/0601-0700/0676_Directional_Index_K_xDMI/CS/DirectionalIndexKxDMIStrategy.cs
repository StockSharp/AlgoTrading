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

/// <summary>Directional Index K xDMI trading rules.</summary>
public class DirectionalIndexKxDMIStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _diLength;
	private readonly StrategyParam<decimal> _keyLevel;
	private DateTime _lastTime;
	private Order _pending;
	private decimal? _previousDifference;

	/// <summary>Initializes the strategy parameters.</summary>
	public DirectionalIndexKxDMIStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_diLength = Param<int>(nameof(DiLength), 14).SetDisplay(nameof(DiLength), "DiLength calculation length.", "Parameters");
		_keyLevel = Param<decimal>(nameof(KeyLevel), 10m).SetDisplay(nameof(KeyLevel), "KeyLevel threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>DiLength calculation length.</summary>
	public int DiLength
	{
		get => _diLength.Value;
		set => _diLength.Value = value;
	}

	/// <summary>KeyLevel threshold.</summary>
	public decimal KeyLevel
	{
		get => _keyLevel.Value;
		set => _keyLevel.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousDifference = null;
		_indicators.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || DiLength < 1 || KeyLevel <= 0m || KeyLevel >= 100m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
		}
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;

		_lastTime = candle.OpenTime;
		var plus = Di(true, DiLength, candle); var minus = Di(false, DiLength, candle); if (plus is null || minus is null) return;
		var difference = plus - minus; var before = _previousDifference; _previousDifference = difference;
		if (!CanTrade() || before is null) return;
		if (Position != 0m && Math.Abs(difference.Value) < KeyLevel) MoveTo(0m);
		else if (before <= KeyLevel && difference > KeyLevel && Position <= 0m) MoveTo(Volume);
		else if (before >= -KeyLevel && difference < -KeyLevel && Position >= 0m) MoveTo(-Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private decimal? Di(bool plus, int length, ICandleMessage candle) => ReadCandle(Indicator(plus ? "di+" : "di-", () => plus ? new DiPlus { Length = length } : new DiMinus { Length = length }), candle);

	private readonly Dictionary<string, IIndicator> _indicators = new();

	private IIndicator Indicator(string key, Func<IIndicator> create)
	{
		if (!_indicators.TryGetValue(key, out var indicator)) _indicators.Add(key, indicator = create());
		return indicator;
	}

	private static decimal? ReadCandle(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(new CandleIndicatorValue(indicator, candle));
		return indicator.IsFormed && !value.IsEmpty ? value.GetValue<decimal>() : null;
	}

}
