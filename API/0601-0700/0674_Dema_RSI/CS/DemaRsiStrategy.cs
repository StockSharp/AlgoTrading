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

/// <summary>Dema RSI Strategy with finalized data and explicit inputs.</summary>
public class DemaRsiStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _maLength;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<int> _rsiSmoothingLength;
	private readonly StrategyParam<decimal> _takeProfitPoints;
	private readonly StrategyParam<decimal> _trailStopPoints;
	private readonly StrategyParam<bool> _useSession;
	private readonly StrategyParam<TimeSpan> _sessionStart;
	private readonly StrategyParam<TimeSpan> _sessionEnd;
	private DateTime _lastTime;
	private Order _pending;
	private ExponentialMovingAverage _ema1, _ema2;
	private RelativeStrengthIndex _rsi;
	private SimpleMovingAverage _smooth;
	private decimal? _previousRsi, _previousSmooth;

	/// <summary>Initializes the strategy parameters.</summary>
	public DemaRsiStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_maLength = Param<int>(nameof(MaLength), 20).SetDisplay(nameof(MaLength), "MaLength calculation length.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "RsiLength calculation length.", "Parameters");
		_rsiSmoothingLength = Param<int>(nameof(RsiSmoothingLength), 5).SetDisplay(nameof(RsiSmoothingLength), "RsiSmoothingLength calculation length.", "Parameters");
		_takeProfitPoints = Param<decimal>(nameof(TakeProfitPoints), 0m).SetDisplay(nameof(TakeProfitPoints), "TakeProfitPoints threshold.", "Parameters");
		_trailStopPoints = Param<decimal>(nameof(TrailStopPoints), 0m).SetDisplay(nameof(TrailStopPoints), "TrailStopPoints threshold.", "Parameters");
		_useSession = Param<bool>("UseSession", false).SetDisplay("UseSession", "UseSession switch.", "Parameters");
		_sessionStart = Param<TimeSpan>(nameof(SessionStart), TimeSpan.FromHours(9)).SetDisplay(nameof(SessionStart), "Inclusive UTC session start.", "Parameters");
		_sessionEnd = Param<TimeSpan>(nameof(SessionEnd), TimeSpan.FromHours(17)).SetDisplay(nameof(SessionEnd), "Exclusive UTC session end.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>MaLength calculation length.</summary>
	public int MaLength
	{
		get => _maLength.Value;
		set => _maLength.Value = value;
	}

	/// <summary>RsiLength calculation length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>RsiSmoothingLength calculation length.</summary>
	public int RsiSmoothingLength
	{
		get => _rsiSmoothingLength.Value;
		set => _rsiSmoothingLength.Value = value;
	}

	/// <summary>TakeProfitPoints threshold.</summary>
	public decimal TakeProfitPoints
	{
		get => _takeProfitPoints.Value;
		set => _takeProfitPoints.Value = value;
	}

	/// <summary>TrailStopPoints threshold.</summary>
	public decimal TrailStopPoints
	{
		get => _trailStopPoints.Value;
		set => _trailStopPoints.Value = value;
	}

	/// <summary>UseSession switch.</summary>
	public bool IsSessionUsed
	{
		get => _useSession.Value;
		set => _useSession.Value = value;
	}

	/// <summary>Inclusive UTC session start.</summary>
	public TimeSpan SessionStart
	{
		get => _sessionStart.Value;
		set => _sessionStart.Value = value;
	}

	/// <summary>Exclusive UTC session end.</summary>
	public TimeSpan SessionEnd
	{
		get => _sessionEnd.Value;
		set => _sessionEnd.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_previousRsi = _previousSmooth = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || MaLength < 1 || RsiLength < 1 || RsiSmoothingLength < 1 || TakeProfitPoints < 0m || TrailStopPoints < 0m || SessionStart < TimeSpan.Zero || SessionEnd < TimeSpan.Zero || SessionStart >= TimeSpan.FromDays(1) || SessionEnd >= TimeSpan.FromDays(1))
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_ema1 = new ExponentialMovingAverage { Length = MaLength }; _ema2 = new ExponentialMovingAverage { Length = MaLength };
		_rsi = new RelativeStrengthIndex { Length = RsiLength }; _smooth = new SimpleMovingAverage { Length = RsiSmoothingLength };
		base.OnStarted2(time);
		if (Security.PriceStep is > 0m && (TakeProfitPoints > 0m || TrailStopPoints > 0m))
			StartProtection(new Unit(TakeProfitPoints * Security.PriceStep.Value, UnitTypes.Absolute), new Unit(TrailStopPoints * Security.PriceStep.Value, UnitTypes.Absolute), TrailStopPoints > 0m, useMarketOrders: true);
		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			var pane = CreateChartArea();
			Plot(pane, _rsi);
			Plot(pane, _smooth);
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
		if (Read(_ema1, candle.ClosePrice, candle.OpenTime) is not decimal first) return;
		if (Read(_ema2, first, candle.OpenTime) is not decimal second) return;
		if (Read(_rsi, 2m * first - second, candle.OpenTime) is not decimal rsi) return;
		var smoothed = Read(_smooth, rsi, candle.OpenTime); var oldRsi = _previousRsi; var oldSmooth = _previousSmooth;
		_previousRsi = rsi; _previousSmooth = smoothed;
		if (smoothed is not decimal smooth || !CanTrade() || !InSession(CurrentTime.TimeOfDay)) return;
		if (oldRsi <= oldSmooth && rsi > smooth && Position <= 0m) MoveTo(Volume);
		else if (oldRsi >= oldSmooth && rsi < smooth && Position >= 0m) MoveTo(-Volume);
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
	private bool InSession(TimeSpan time)
		=> !IsSessionUsed || SessionStart == SessionEnd || (SessionStart < SessionEnd ? time >= SessionStart && time < SessionEnd : time >= SessionStart || time < SessionEnd);

}
