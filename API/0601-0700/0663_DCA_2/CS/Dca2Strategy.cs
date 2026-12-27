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

/// <summary>DCA Strategy 2 with finalized data and explicit inputs.</summary>
public class Dca2Strategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _startYear;
	private readonly StrategyParam<int> _endYear;
	private readonly StrategyParam<decimal> _exitPercent;
	private readonly StrategyParam<decimal> _exitRsi;
	private readonly StrategyParam<int> _rsiLength;
	private DateTime _lastTime;
	private Order _pending;
	private RelativeStrengthIndex _rsi;
	private decimal? _haOpen, _haClose, _previousRsi;
	private bool _endReduced;

	/// <summary>Initializes the strategy parameters.</summary>
	public Dca2Strategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_startYear = Param<int>(nameof(StartYear), 2021).SetDisplay(nameof(StartYear), "StartYear calculation length.", "Parameters");
		_endYear = Param<int>(nameof(EndYear), 9999).SetDisplay(nameof(EndYear), "EndYear calculation length.", "Parameters");
		_exitPercent = Param<decimal>(nameof(ExitPercent), 50m).SetDisplay(nameof(ExitPercent), "ExitPercent threshold.", "Parameters");
		_exitRsi = Param<decimal>(nameof(ExitRsi), 70m).SetDisplay(nameof(ExitRsi), "ExitRsi threshold.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "RsiLength calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>StartYear calculation length.</summary>
	public int StartYear
	{
		get => _startYear.Value;
		set => _startYear.Value = value;
	}

	/// <summary>EndYear calculation length.</summary>
	public int EndYear
	{
		get => _endYear.Value;
		set => _endYear.Value = value;
	}

	/// <summary>ExitPercent threshold.</summary>
	public decimal ExitPercent
	{
		get => _exitPercent.Value;
		set => _exitPercent.Value = value;
	}

	/// <summary>ExitRsi threshold.</summary>
	public decimal ExitRsi
	{
		get => _exitRsi.Value;
		set => _exitRsi.Value = value;
	}

	/// <summary>RsiLength calculation length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_haOpen = _haClose = _previousRsi = null; _endReduced = false;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || StartYear < 1 || EndYear > 9999 || StartYear > EndYear || RsiLength < 1 || ExitPercent <= 0m || ExitPercent > 100m || ExitRsi <= 0m || ExitRsi >= 100m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_rsi = new RelativeStrengthIndex { Length = RsiLength };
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
		var wasRed = _haOpen is decimal o && _haClose < o;
		_haOpen = _haOpen is decimal old ? (old + _haClose.Value) / 2m : (candle.OpenPrice + candle.ClosePrice) / 2m;
		_haClose = (candle.OpenPrice + candle.HighPrice + candle.LowPrice + candle.ClosePrice) / 4m;
		var rsi = Read(_rsi, candle.ClosePrice, candle.OpenTime); var oldRsi = _previousRsi; _previousRsi = rsi;
		if (!CanTrade()) return;
		if (CurrentTime.Year > EndYear)
		{ if (!_endReduced) { Reduce(); _endReduced = true; } return; }
		if (CurrentTime.Year < StartYear || rsi is not decimal current) return;
		if (Position > 0m && oldRsi >= ExitRsi && current < ExitRsi) { Reduce(); return; }
		if (wasRed && _haClose > _haOpen) MoveTo(Position + Volume);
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
	private void Reduce()
	{
		if (Position <= 0m) return;
		var step = Security.VolumeStep is > 0m ? Security.VolumeStep.Value : 0.001m;
		var quantity = Math.Floor(Position * ExitPercent / 100m / step) * step;
		if (quantity > 0m && !(Security.MinVolume is > 0m && quantity < Security.MinVolume.Value)) MoveTo(Position - quantity);
	}

}
