namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Covid Statistics Tracker Strategy with finalized data and explicit inputs.</summary>
public class CovidStatisticsTrackerStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<string> _region;
	private readonly StrategyParam<int> _lookback;
	private DateTime _lastTime;
	private Order _pending;
	private readonly Dictionary<string, List<(DateTime published, decimal cases)>> _cases = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Initializes the strategy parameters.</summary>
	public CovidStatisticsTrackerStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_region = Param<string>(nameof(Region), "US").SetDisplay(nameof(Region), "Region selection.", "Parameters");
		_lookback = Param<int>(nameof(Lookback), 2).SetDisplay(nameof(Lookback), "Lookback calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Region selection.</summary>
	public string Region
	{
		get => _region.Value;
		set => _region.Value = value;
	}

	/// <summary>Lookback calculation length.</summary>
	public int Lookback
	{
		get => _lookback.Value;
		set => _lookback.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_cases.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || string.IsNullOrWhiteSpace(Region) || Lookback < 1)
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
		var growth = GetGrowth(candle.OpenTime);
		if (!CanTrade() || growth is not decimal ratio) return;
		if (ratio < 1m) MoveTo(Volume); else if (ratio > 1m) MoveTo(-Volume);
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
	/// <summary>Supplies a UTC publication of cumulative cases for one region; prices are never used as case data.</summary>
	public void PublishCases(string region, DateTime published, decimal cases)
	{
		if (string.IsNullOrWhiteSpace(region) || published.Kind != DateTimeKind.Utc || cases < 0m) throw new InvalidOperationException("A region, UTC publication timestamp and nonnegative cumulative case count are required.");
		if (!_cases.TryGetValue(region, out var values)) _cases.Add(region, values = []);
		if (values.Count > 0 && (published <= values[^1].published || cases < values[^1].cases)) throw new InvalidOperationException("Case publications must be chronological and cumulative.");
		values.Add((published, cases));
	}

	/// <summary>Ratio of the most recent Lookback case increment to its preceding equal-sized window, using only published observations.</summary>
	public decimal? GetGrowth(DateTime time)
	{
		if (Lookback < 1 || !_cases.TryGetValue(Region, out var values)) return null;
		var visible = values.Where(v => v.published <= time).TakeLast(2 * Lookback + 1).ToArray();
		if (visible.Length < 2 * Lookback + 1) return null;
		var previous = visible[Lookback].cases - visible[0].cases;
		return previous > 0m ? (visible[^1].cases - visible[Lookback].cases) / previous : null;
	}
}
