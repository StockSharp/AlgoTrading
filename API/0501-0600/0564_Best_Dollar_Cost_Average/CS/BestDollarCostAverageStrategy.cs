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

/// <summary>Best Dollar Cost Average strategy.</summary>
public class BestDollarCostAverageStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<decimal> _pAmountPerPeriod;
	private readonly StrategyParam<string> _pInterval;
	private readonly StrategyParam<DateTime> _pStartDate;
	private readonly StrategyParam<DateTime> _pEndDate;
	private DateTime? _previousPeriod;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public BestDollarCostAverageStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pAmountPerPeriod = Param(nameof(AmountPerPeriod), 100m).SetDisplay("Amount Per Period", "Amount Per Period", "Strategy");
		_pInterval = Param(nameof(Interval), "Weekly").SetDisplay("Interval", "Interval", "Strategy");
		_pStartDate = Param(nameof(StartDate), new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("Start Date", "Start Date", "Strategy");
		_pEndDate = Param(nameof(EndDate), new DateTime(2020, 1, 28, 0, 0, 0, DateTimeKind.Utc)).SetDisplay("End Date", "End Date", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Amount Per Period.</summary>
	public decimal AmountPerPeriod
	{
		get => _pAmountPerPeriod.Value;
		set => _pAmountPerPeriod.Value = value;
	}

	/// <summary>Interval.</summary>
	public string Interval
	{
		get => _pInterval.Value;
		set => _pInterval.Value = value;
	}

	/// <summary>Start Date.</summary>
	public DateTime StartDate
	{
		get => _pStartDate.Value;
		set => _pStartDate.Value = value;
	}

	/// <summary>End Date.</summary>
	public DateTime EndDate
	{
		get => _pEndDate.Value;
		set => _pEndDate.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> Security is null ? [] : [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		ResetState();
	}

	private void ResetState()
	{
		_lastTime = default;
		_pendingOrder = null;
		_previousPeriod = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (AmountPerPeriod <= 0m || StartDate.Kind != DateTimeKind.Utc || EndDate.Kind != DateTimeKind.Utc || StartDate > EndDate || Interval is not ("Daily" or "Weekly" or "Monthly"))
			throw new InvalidOperationException("A positive budget, UTC date range, and Daily, Weekly, or Monthly interval are required.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
		}
	}

	private bool CanTrade => IsFormedAndOnlineAndAllowTrading()
		&& (_pendingOrder is null || _pendingOrder.State is OrderStates.Done or OrderStates.Failed);

	private void ApplyTarget(decimal target)
	{
		var delta = target - Position;
		if (delta > 0m)
			_pendingOrder = BuyMarket(delta);
		else if (delta < 0m)
			_pendingOrder = SellMarket(-delta);
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		if (!CanTrade || candle.ClosePrice <= 0m)
			return;
		var date = candle.OpenTime.Date;
		if (date < StartDate.Date || date > EndDate.Date)
			return;
		var period = Interval switch
		{
			"Daily" => date,
			"Weekly" => date.AddDays(-((int)date.DayOfWeek + 6) % 7),
			_ => new DateTime(date.Year, date.Month, 1, 0, 0, 0, DateTimeKind.Utc),
		};
		if (_previousPeriod == period)
			return;
		var step = Security.VolumeStep ?? 1m;
		var quantity = Math.Floor(AmountPerPeriod / candle.ClosePrice / step) * step;
		if (Security.MaxVolume is decimal maximum)
			quantity = Math.Min(quantity, Math.Floor(maximum / step) * step);
		if (quantity < (Security.MinVolume ?? step))
			return;
		ApplyTarget(Position + quantity);
		_previousPeriod = period;
	}

}
