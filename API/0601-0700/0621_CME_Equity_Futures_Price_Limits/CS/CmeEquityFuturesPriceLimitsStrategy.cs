namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;
using Ecng.Logging;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>CME Equity Futures Price Limits</summary>
public class CmeEquityFuturesPriceLimitsStrategy : Strategy
{
	private readonly StrategyParam<decimal> _manualReference;
	private readonly StrategyParam<bool> _showLimitDownLevels;
	private readonly StrategyParam<int> _offsetHour;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime, _date;

	/// <summary>Frozen daily reference, unavailable before the configured UTC hour.</summary>
	public decimal? ReferencePrice { get; private set; }

	/// <summary>Timestamp of the candle establishing the current reference.</summary>
	public DateTime? ReferenceTime { get; private set; }

	/// <summary>Reference plus five percent.</summary>
	public decimal? LimitUp5 => ReferencePrice * 1.05m;

	/// <summary>Reference minus five percent.</summary>
	public decimal? LimitDown5 => ReferencePrice * 0.95m;

	/// <summary>Optional seven-percent downside reference.</summary>
	public decimal? LimitDown7 => IsLimitDownLevelsShown ? ReferencePrice * 0.93m : null;

	/// <summary>Optional thirteen-percent downside reference.</summary>
	public decimal? LimitDown13 => IsLimitDownLevelsShown ? ReferencePrice * 0.87m : null;

	/// <summary>Optional twenty-percent downside reference.</summary>
	public decimal? LimitDown20 => IsLimitDownLevelsShown ? ReferencePrice * 0.80m : null;

	/// <summary>Initializes the strategy parameters.</summary>
	public CmeEquityFuturesPriceLimitsStrategy()
	{
		_manualReference = Param<decimal>(nameof(ManualReference), 0m).SetDisplay(nameof(ManualReference), "Manual reference price; zero enables daily capture.", "Parameters");
		_showLimitDownLevels = Param<bool>("ShowLimitDownLevels", true).SetDisplay("ShowLimitDownLevels", "Publish the additional downside levels.", "Parameters");
		_offsetHour = Param<int>(nameof(OffsetHour), 0).SetDisplay(nameof(OffsetHour), "UTC hour of the first eligible daily reference candle.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");

	}

	/// <summary>Manual reference price; zero enables daily capture.</summary>
	public decimal ManualReference
	{
		get => _manualReference.Value;
		set => _manualReference.Value = value;
	}

	/// <summary>Publish the additional downside levels.</summary>
	public bool IsLimitDownLevelsShown
	{
		get => _showLimitDownLevels.Value;
		set => _showLimitDownLevels.Value = value;
	}

	/// <summary>UTC hour of the first eligible daily reference candle.</summary>
	public int OffsetHour
	{
		get => _offsetHour.Value;
		set => _offsetHour.Value = value;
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
		base.OnReseted(); _lastTime = _date = default; ReferencePrice = null; ReferenceTime = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		ValidateParameters(); base.OnStarted2(time);
		SubscribeCandles(CandleType).Bind(c => Evaluate(c)).Start();
	}

	/// <summary>Updates daily reference levels from a new finished candle; never registers orders.</summary>
	public decimal? Evaluate(ICandleMessage candle)
	{
		ValidateParameters();
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime) return null;
		_lastTime = candle.OpenTime;
		if (_date != candle.OpenTime.Date) { _date = candle.OpenTime.Date; ReferencePrice = null; ReferenceTime = null; }
		if (ManualReference > 0m && ReferencePrice != ManualReference
			|| ReferencePrice is null && candle.OpenTime.Hour >= OffsetHour)
		{
			ReferencePrice = ManualReference > 0m ? ManualReference : candle.ClosePrice;
			ReferenceTime = candle.OpenTime;
			this.AddInfoLog("UTC reference {0:O}: {1}; +5%={2}; -5%={3}", ReferenceTime, ReferencePrice, LimitUp5, LimitDown5);
			if (IsLimitDownLevelsShown) this.AddInfoLog("Downside levels: -7%={0}; -13%={1}; -20%={2}", LimitDown7, LimitDown13, LimitDown20);
		}
		return ReferencePrice;
	}

	private void ValidateParameters()
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || ManualReference < 0m || OffsetHour < 0 || OffsetHour > 23)
			throw new InvalidOperationException("A positive candle interval, nonnegative manual reference and UTC hour in [0,23] are required.");
	}
}
