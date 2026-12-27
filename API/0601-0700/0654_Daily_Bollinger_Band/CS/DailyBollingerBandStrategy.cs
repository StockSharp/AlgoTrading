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

/// <summary>Daily Bollinger Band Strategy with finalized data and explicit inputs.</summary>
public class DailyBollingerBandStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _bollingerLength;
	private readonly StrategyParam<decimal> _bollingerMultiplier;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<decimal> _accountCapital;
	private readonly StrategyParam<decimal> _riskPercent;
	private readonly StrategyParam<decimal> _atrRiskMultiplier;
	private DateTime _lastTime;
	private Order _pending;
	private AverageTrueRange _atr;
	private readonly Queue<decimal> _closes = new();
	private decimal? _previousClose, _previousMid, _previousUpper, _previousLower;

	/// <summary>Initializes the strategy parameters.</summary>
	public DailyBollingerBandStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_bollingerLength = Param<int>(nameof(BollingerLength), 20).SetDisplay(nameof(BollingerLength), "BollingerLength calculation length.", "Parameters");
		_bollingerMultiplier = Param<decimal>(nameof(BollingerMultiplier), 2m).SetDisplay(nameof(BollingerMultiplier), "BollingerMultiplier threshold.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 14).SetDisplay(nameof(AtrLength), "AtrLength calculation length.", "Parameters");
		_accountCapital = Param<decimal>(nameof(AccountCapital), 100000m).SetDisplay(nameof(AccountCapital), "AccountCapital threshold.", "Parameters");
		_riskPercent = Param<decimal>(nameof(RiskPercent), 1m).SetDisplay(nameof(RiskPercent), "RiskPercent threshold.", "Parameters");
		_atrRiskMultiplier = Param<decimal>(nameof(AtrRiskMultiplier), 2m).SetDisplay(nameof(AtrRiskMultiplier), "AtrRiskMultiplier threshold.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>BollingerLength calculation length.</summary>
	public int BollingerLength
	{
		get => _bollingerLength.Value;
		set => _bollingerLength.Value = value;
	}

	/// <summary>BollingerMultiplier threshold.</summary>
	public decimal BollingerMultiplier
	{
		get => _bollingerMultiplier.Value;
		set => _bollingerMultiplier.Value = value;
	}

	/// <summary>AtrLength calculation length.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>AccountCapital threshold.</summary>
	public decimal AccountCapital
	{
		get => _accountCapital.Value;
		set => _accountCapital.Value = value;
	}

	/// <summary>RiskPercent threshold.</summary>
	public decimal RiskPercent
	{
		get => _riskPercent.Value;
		set => _riskPercent.Value = value;
	}

	/// <summary>AtrRiskMultiplier threshold.</summary>
	public decimal AtrRiskMultiplier
	{
		get => _atrRiskMultiplier.Value;
		set => _atrRiskMultiplier.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_closes.Clear(); _previousClose = _previousMid = _previousUpper = _previousLower = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BollingerLength < 2 || BollingerMultiplier <= 0m || AtrLength < 1 || AccountCapital <= 0m || RiskPercent <= 0m || RiskPercent > 100m || AtrRiskMultiplier <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_atr = new AverageTrueRange { Length = AtrLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(CreateChartArea(), _atr);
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
		var atrValue = _atr.Process(new CandleIndicatorValue(_atr, candle));
		_closes.Enqueue(candle.ClosePrice); while (_closes.Count > BollingerLength) _closes.Dequeue();
		if (_closes.Count < BollingerLength) return;
		var mid = _closes.Average(); var sd = (decimal)Math.Sqrt((double)_closes.Average(v => (v - mid) * (v - mid)));
		var upper = mid + BollingerMultiplier * sd; var lower = mid - BollingerMultiplier * sd;
		var oldClose = _previousClose; var oldMid = _previousMid; var oldUpper = _previousUpper; var oldLower = _previousLower;
		_previousClose = candle.ClosePrice; _previousMid = mid; _previousUpper = upper; _previousLower = lower;
		if (!_atr.IsFormed || atrValue.IsEmpty || !CanTrade()) return;
		if (Position > 0m && oldClose >= oldMid && candle.ClosePrice < mid || Position < 0m && oldClose <= oldMid && candle.ClosePrice > mid) { MoveTo(0m); return; }
		if (Position != 0m) return;
		var direction = oldClose <= oldUpper && candle.ClosePrice > upper && mid > oldMid && upper > oldUpper && lower > oldLower ? 1
			: oldClose >= oldLower && candle.ClosePrice < lower && mid < oldMid && upper < oldUpper && lower < oldLower ? -1 : 0;
		if (direction == 0) return;
		var quantity = QuoteVolume(AccountCapital * RiskPercent / 100m, atrValue.GetValue<decimal>() * AtrRiskMultiplier);
		if (quantity > 0m) MoveTo(direction * quantity);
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
	private decimal QuoteVolume(decimal budget, decimal price)
	{
		if (budget <= 0m || price <= 0m) return 0m;
		var step = Security.VolumeStep is > 0m ? Security.VolumeStep.Value : 0.001m;
		var maximum = Security.MaxVolume is > 0m ? Security.MaxVolume.Value : decimal.MaxValue;
		var quantity = Math.Floor(Math.Min(budget / price, maximum) / step) * step;
		return quantity > 0m && !(Security.MinVolume is > 0m && quantity < Security.MinVolume.Value) ? quantity : 0m;
	}

}
