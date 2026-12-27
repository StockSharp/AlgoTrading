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

/// <summary>Advanced Multi Seasonality strategy.</summary>
public class AdvancedMultiSeasonalityStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<string[]> _pPeriods;
	private (int month, int day, int days, Sides side)[] _periods = [];
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AdvancedMultiSeasonalityStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pPeriods = Param<string[]>(nameof(Periods), []).SetDisplay("Periods", "Up to four MM-dd|holdingDays|Buy or Sell seasonal schedules", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Periods.</summary>
	public string[] Periods
	{
		get => _pPeriods.Value;
		set => _pPeriods.Value = value;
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
		_periods = [];
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (Periods is null || Periods.Length is < 1 or > 4)
			throw new InvalidOperationException("Configure between one and four seasonal periods as MM-dd|holdingDays|Buy/Sell.");
		_periods = Periods.Select(value =>
		{
			var parts = value.Split('|');
			if (parts.Length != 3 || !DateTime.TryParseExact("2000-" + parts[0], "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date)
				|| !int.TryParse(parts[1], out var days) || days is < 1 or > 366 || !Enum.TryParse<Sides>(parts[2], false, out var side) || !Enum.IsDefined(side))
				throw new InvalidOperationException("A seasonal period must be MM-dd|holdingDays|Buy/Sell with one to 366 holding days.");
			return (date.Month, date.Day, days, side);
		}).ToArray();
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
		if (!CanTrade)
			return;
		var date = candle.OpenTime.Date;
		var target = 0m;
		foreach (var period in _periods)
		{
			var active = new[] { date.Year - 1, date.Year }.Where(year => year > 0).Any(year =>
			{
				if (period.day > DateTime.DaysInMonth(year, period.month))
					return false;
				var start = new DateTime(year, period.month, period.day, 0, 0, 0, DateTimeKind.Utc);
				return date >= start && date < start.AddDays(period.days);
			});
			if (!active)
				continue;
			target = period.side == Sides.Buy ? Volume : -Volume;
			break;
		}
		if (target != Position)
			ApplyTarget(target);
	}

}
