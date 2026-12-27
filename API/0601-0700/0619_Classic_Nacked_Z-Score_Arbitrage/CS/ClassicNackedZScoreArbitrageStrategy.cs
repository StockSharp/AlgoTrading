namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Charting;
using StockSharp.Messages;

/// <summary>Classic Nacked Z-Score Arbitrage Strategy</summary>
public class ClassicNackedZScoreArbitrageStrategy : Strategy
{
	private readonly StrategyParam<int> _lookbackPeriod;
	private readonly StrategyParam<decimal> _zScoreThreshold;
	private readonly StrategyParam<Security> _secondSecurity;
	private readonly StrategyParam<DataType> _candleType;
	private readonly Dictionary<string, ICandleMessage> _latest = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, decimal> _positions = new(StringComparer.OrdinalIgnoreCase);
	private readonly Queue<decimal> _spreads = new();
	private readonly Dictionary<Security, IChartTradeElement> _tradeLayers = [];
	private readonly List<Order> _pending = [];
	private DateTime _lastPairTime;

	/// <summary>Initializes the strategy parameters.</summary>
	public ClassicNackedZScoreArbitrageStrategy()
	{
		_lookbackPeriod = Param<int>(nameof(LookbackPeriod), 20).SetDisplay(nameof(LookbackPeriod), "Synchronized raw-price spread window.", "Parameters");
		_zScoreThreshold = Param<decimal>(nameof(ZScoreThreshold), 2m).SetDisplay(nameof(ZScoreThreshold), "Absolute entry Z-score.", "Parameters");
		_secondSecurity = Param<Security>(nameof(SecondSecurity), null).SetDisplay(nameof(SecondSecurity), "Required second security with a different ID.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending.Add(order);
		OwnTradeReceived += (_, trade) =>
		{
			if (_tradeLayers.TryGetValue(trade.Order.Security, out var layer))
			{
				var chart = GetChart();
				var data = chart.CreateData();
				data.Group(trade.Trade.ServerTime).Add(layer, trade);
				chart.Draw(data);
			}
			var id = trade.Order.Security.Id;
			_positions[id] = _positions.GetValueOrDefault(id) + (trade.Order.Side == Sides.Buy ? 1m : -1m) * trade.Trade.Volume;
		};
	}

	/// <summary>Synchronized raw-price spread window.</summary>
	public int LookbackPeriod
	{
		get => _lookbackPeriod.Value;
		set => _lookbackPeriod.Value = value;
	}

	/// <summary>Absolute entry Z-score.</summary>
	public decimal ZScoreThreshold
	{
		get => _zScoreThreshold.Value;
		set => _zScoreThreshold.Value = value;
	}

	/// <summary>Required second security with a different ID.</summary>
	public Security SecondSecurity
	{
		get => _secondSecurity.Value;
		set => _secondSecurity.Value = value;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		if (SecondSecurity is null || string.Equals(Security.Id, SecondSecurity.Id, StringComparison.OrdinalIgnoreCase))
			throw new InvalidOperationException("SecondSecurity must be configured with a distinct security ID.");
		return [(Security, CandleType), (SecondSecurity, CandleType)];
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted(); _tradeLayers.Clear(); _latest.Clear(); _positions.Clear(); _spreads.Clear(); _pending.Clear(); _lastPairTime = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || LookbackPeriod < 2 || ZScoreThreshold <= 0m || Volume <= 0m)
			throw new InvalidOperationException("A positive candle interval, spread window, threshold and volume are required.");
		var legs = GetWorkingSecurities().ToArray();
		foreach (var (security, _) in legs)
		{
			if (security.VolumeStep is decimal step && (step <= 0m || Volume % step != 0m)
				|| security.MinVolume is decimal minimum && Volume < minimum || security.MaxVolume is decimal maximum && Volume > maximum)
				throw new InvalidOperationException("Volume must satisfy both securities' volume grids and bounds.");
		}
		base.OnStarted2(time);
		_tradeLayers.Clear();
		foreach (var (security, _) in legs)
		{
			var candles = SubscribeCandles(CandleType, true, security);
			if (CreateChartArea() is { } area)
			{
				area.Title = security.Id;
				DrawCandles(area, candles);
				_tradeLayers[security] = area.AddTrades();
			}
			candles.Bind(c => ProcessLeg(security, c)).Start();
		}
	}

	/// <summary>Own filled position for one leg, independent of the aggregate strategy position.</summary>
	public decimal GetLegPosition(Security security) => _positions.GetValueOrDefault(security.Id);

	private void ProcessLeg(Security security, ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.SecurityId != security.Id.ToSecurityId()
			|| _latest.TryGetValue(security.Id, out var previous) && candle.OpenTime <= previous.OpenTime) return;
		_latest[security.Id] = candle;
		if (!_latest.TryGetValue(Security.Id, out var first) || !_latest.TryGetValue(SecondSecurity.Id, out var second)
			|| first.OpenTime != second.OpenTime || first.OpenTime <= _lastPairTime) return;
		_lastPairTime = first.OpenTime;
		_spreads.Enqueue(first.ClosePrice - second.ClosePrice); while (_spreads.Count > LookbackPeriod) _spreads.Dequeue();
		_pending.RemoveAll(order => order.State is OrderStates.Done or OrderStates.Failed);
		if (_spreads.Count != LookbackPeriod || _pending.Count != 0 || !IsFormedAndOnlineAndAllowTrading()) return;
		var mean = _spreads.Average(); var sd = (decimal)Math.Sqrt((double)_spreads.Average(v => (v - mean) * (v - mean)));
		var z = sd > 0m ? (_spreads.Last() - mean) / sd : 0m;
		var held = GetLegPosition(Security);
		if (held > 0m && z >= 0m || held < 0m && z <= 0m) { MovePair(0m); return; }
		if (held != 0m || GetLegPosition(SecondSecurity) != 0m) return;
		if (z > ZScoreThreshold) MovePair(-Volume);
		else if (z < -ZScoreThreshold) MovePair(Volume);
	}

	private void MovePair(decimal firstTarget)
	{
		foreach (var (security, target) in new[] { (Security, firstTarget), (SecondSecurity, -firstTarget) })
		{
			var delta = target - GetLegPosition(security); if (delta == 0m) continue;
			RegisterOrder(new Order { Security = security, Portfolio = Portfolio, Side = delta > 0m ? Sides.Buy : Sides.Sell, Volume = Math.Abs(delta), Type = OrderTypes.Market });
		}
	}
}
