namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>DCA Simulation for CryptoCommunity Strategy with finalized data and explicit inputs.</summary>
public class DcaSimulationForCryptoCommunityStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<decimal> _baseAmount;
	private readonly StrategyParam<decimal> _dcaAmount;
	private readonly StrategyParam<int> _dcaEveryCandles;
	private readonly StrategyParam<bool> _isDcaEnabled;
	private readonly StrategyParam<decimal> _safetyAmount;
	private readonly StrategyParam<decimal> _safetyDeviationPercent;
	private readonly StrategyParam<bool> _isSafetyEnabled;
	private readonly StrategyParam<decimal> _takeProfitPercent;
	private readonly StrategyParam<decimal> _trailPercent;
	private readonly StrategyParam<bool> _isTrailingEnabled;
	private readonly StrategyParam<DateTime> _startDate;
	private readonly StrategyParam<DateTime> _endDate;
	private DateTime _lastTime;
	private Order _pending;
	private decimal _entryPrice, _filledPosition, _peak, _profitPeak;
	private bool _armed;
	private int _bar, _entryBar;

	/// <summary>Initializes the strategy parameters.</summary>
	public DcaSimulationForCryptoCommunityStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_baseAmount = Param<decimal>(nameof(BaseAmount), 100m).SetDisplay(nameof(BaseAmount), "BaseAmount threshold.", "Parameters");
		_dcaAmount = Param<decimal>(nameof(DcaAmount), 10m).SetDisplay(nameof(DcaAmount), "DcaAmount threshold.", "Parameters");
		_dcaEveryCandles = Param<int>(nameof(DcaEveryCandles), 30).SetDisplay(nameof(DcaEveryCandles), "DcaEveryCandles calculation length.", "Parameters");
		_isDcaEnabled = Param<bool>(nameof(IsDcaEnabled), true).SetDisplay(nameof(IsDcaEnabled), "IsDcaEnabled switch.", "Parameters");
		_safetyAmount = Param<decimal>(nameof(SafetyAmount), 100m).SetDisplay(nameof(SafetyAmount), "SafetyAmount threshold.", "Parameters");
		_safetyDeviationPercent = Param<decimal>(nameof(SafetyDeviationPercent), 15m).SetDisplay(nameof(SafetyDeviationPercent), "SafetyDeviationPercent threshold.", "Parameters");
		_isSafetyEnabled = Param<bool>(nameof(IsSafetyEnabled), true).SetDisplay(nameof(IsSafetyEnabled), "IsSafetyEnabled switch.", "Parameters");
		_takeProfitPercent = Param<decimal>(nameof(TakeProfitPercent), 1000m).SetDisplay(nameof(TakeProfitPercent), "TakeProfitPercent threshold.", "Parameters");
		_trailPercent = Param<decimal>(nameof(TrailPercent), 25m).SetDisplay(nameof(TrailPercent), "TrailPercent threshold.", "Parameters");
		_isTrailingEnabled = Param<bool>(nameof(IsTrailingEnabled), true).SetDisplay(nameof(IsTrailingEnabled), "IsTrailingEnabled switch.", "Parameters");
		_startDate = Param<DateTime>(nameof(StartDate), new DateTime(2021, 11, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay(nameof(StartDate), "Inclusive first investment date.", "Parameters");
		_endDate = Param<DateTime>(nameof(EndDate), new DateTime(9999, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay(nameof(EndDate), "Exclusive last investment date.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var current = Position;
			if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition))
			{
				_entryPrice = trade.Trade.Price;
			}
			else if (Math.Abs(current) > Math.Abs(_filledPosition))
			{
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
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

	/// <summary>BaseAmount threshold.</summary>
	public decimal BaseAmount
	{
		get => _baseAmount.Value;
		set => _baseAmount.Value = value;
	}

	/// <summary>DcaAmount threshold.</summary>
	public decimal DcaAmount
	{
		get => _dcaAmount.Value;
		set => _dcaAmount.Value = value;
	}

	/// <summary>DcaEveryCandles calculation length.</summary>
	public int DcaEveryCandles
	{
		get => _dcaEveryCandles.Value;
		set => _dcaEveryCandles.Value = value;
	}

	/// <summary>IsDcaEnabled switch.</summary>
	public bool IsDcaEnabled
	{
		get => _isDcaEnabled.Value;
		set => _isDcaEnabled.Value = value;
	}

	/// <summary>SafetyAmount threshold.</summary>
	public decimal SafetyAmount
	{
		get => _safetyAmount.Value;
		set => _safetyAmount.Value = value;
	}

	/// <summary>SafetyDeviationPercent threshold.</summary>
	public decimal SafetyDeviationPercent
	{
		get => _safetyDeviationPercent.Value;
		set => _safetyDeviationPercent.Value = value;
	}

	/// <summary>IsSafetyEnabled switch.</summary>
	public bool IsSafetyEnabled
	{
		get => _isSafetyEnabled.Value;
		set => _isSafetyEnabled.Value = value;
	}

	/// <summary>TakeProfitPercent threshold.</summary>
	public decimal TakeProfitPercent
	{
		get => _takeProfitPercent.Value;
		set => _takeProfitPercent.Value = value;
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

	/// <summary>Inclusive first investment date.</summary>
	public DateTime StartDate
	{
		get => _startDate.Value;
		set => _startDate.Value = value;
	}

	/// <summary>Exclusive last investment date.</summary>
	public DateTime EndDate
	{
		get => _endDate.Value;
		set => _endDate.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_entryPrice = _filledPosition = _peak = _profitPeak = 0m; _armed = false; _bar = _entryBar = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || BaseAmount <= 0m || DcaAmount <= 0m || SafetyAmount <= 0m || DcaEveryCandles < 1 || SafetyDeviationPercent <= 0m || SafetyDeviationPercent >= 100m || TakeProfitPercent <= 0m || TrailPercent <= 0m || TrailPercent >= 100m || StartDate >= EndDate)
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
		_bar++;
		if (!CanTrade()) return;
		if (candle.OpenTime.Date >= EndDate.Date) { if (Position > 0m) MoveTo(0m); return; }
		if (candle.OpenTime.Date < StartDate.Date) return;
		var budget = 0m;
		if (Position == 0m) { _entryBar = _bar; _peak = candle.ClosePrice; _profitPeak = 0m; _armed = false; budget = BaseAmount; }
		else if (Position > 0m)
		{
			_peak = Math.Max(_peak, candle.ClosePrice);
			if (candle.ClosePrice >= _entryPrice * (1m + TakeProfitPercent / 100m)) { _armed = true; _profitPeak = Math.Max(_profitPeak, candle.ClosePrice); }
			if (_armed && (!IsTrailingEnabled || candle.ClosePrice <= _profitPeak * (1m - TrailPercent / 100m))) { MoveTo(0m); return; }
			if (IsSafetyEnabled && candle.ClosePrice <= _peak * (1m - SafetyDeviationPercent / 100m)) { budget = SafetyAmount; _peak = candle.ClosePrice; }
			else if (IsDcaEnabled && (_bar - _entryBar) % DcaEveryCandles == 0) budget = DcaAmount;
		}
		var quantity = QuoteVolume(budget, candle.ClosePrice); if (quantity > 0m) MoveTo(Position + quantity);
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
