namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Indicators;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Configuration;
using StockSharp.Messages;

/// <summary>Correlation Mean Reversion strategy.</summary>
public class CorrelationMeanReversionStrategy : Strategy
{
	private readonly StrategyParam<string> _pSecurity2Id;
	private readonly StrategyParam<int> _pCorrelationPeriod;
	private readonly StrategyParam<int> _pLookbackPeriod;
	private readonly StrategyParam<decimal> _pDeviationThreshold;
	private readonly StrategyParam<decimal> _pExitThreshold;
	private readonly StrategyParam<decimal> _pDivergenceThreshold;
	private readonly StrategyParam<decimal> _pStopLossPercent;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private Correlation _correlation;
	private DateTime _lastTime;
	private Order _pendingOrder;
	private readonly Dictionary<DateTime, ICandleMessage> _primary = [];
	private readonly Dictionary<DateTime, ICandleMessage> _secondary = [];
	private readonly Queue<decimal> _correlations = [];
	private DateTime _secondaryTime;
	private DateTime _pairTime;
	private decimal? _previousA;
	private decimal? _previousB;
	private bool _wasLow;
	private int _cooldown;

	/// <summary>Initializes the strategy parameters.</summary>
	public CorrelationMeanReversionStrategy()
	{
		_pSecurity2Id = Param(nameof(Security2Id), Paths.HistoryDefaultSecurity2)
			.SetDisplay("Second Security Id", "Identifier of the secondary security", "General");
		_pCorrelationPeriod = Param(nameof(CorrelationPeriod), 20)
			.SetRange(5, 100)
			.SetDisplay("Correlation Period", "Rolling period for the correlation indicator", "Indicators");
		_pLookbackPeriod = Param(nameof(LookbackPeriod), 20)
			.SetRange(10, 150)
			.SetDisplay("Lookback Period", "Lookback period for correlation statistics", "Indicators");
		_pDeviationThreshold = Param(nameof(DeviationThreshold), 2m)
			.SetRange(0.25m, 3m)
			.SetDisplay("Deviation Threshold", "Absolute Z-score required for entry", "Signals");
		_pExitThreshold = Param(nameof(ExitThreshold), 0.15m)
			.SetRange(0m, 2m)
			.SetDisplay("Exit Threshold", "Z-score threshold used for exit", "Signals");
		_pDivergenceThreshold = Param(nameof(DivergenceThreshold), 0.003m)
			.SetRange(0.0005m, 0.05m)
			.SetDisplay("Divergence Threshold", "Minimum one-bar divergence between the two instruments", "Signals");
		_pStopLossPercent = Param(nameof(StopLossPercent), 2m)
			.SetRange(0.5m, 10m)
			.SetDisplay("Stop Loss %", "Stop loss percentage", "Risk");
		_pCooldownBars = Param(nameof(CooldownBars), 120)
			.SetRange(1, 500)
			.SetDisplay("Cooldown Bars", "Bars to wait after each order", "Risk");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Candle series for both instruments", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Security2Id.</summary>
	public string Security2Id
	{
		get => _pSecurity2Id.Value;
		set => _pSecurity2Id.Value = value;
	}

	/// <summary>Correlation Period.</summary>
	public int CorrelationPeriod
	{
		get => _pCorrelationPeriod.Value;
		set => _pCorrelationPeriod.Value = value;
	}

	/// <summary>Lookback Period.</summary>
	public int LookbackPeriod
	{
		get => _pLookbackPeriod.Value;
		set => _pLookbackPeriod.Value = value;
	}

	/// <summary>Deviation Threshold.</summary>
	public decimal DeviationThreshold
	{
		get => _pDeviationThreshold.Value;
		set => _pDeviationThreshold.Value = value;
	}

	/// <summary>Exit Threshold.</summary>
	public decimal ExitThreshold
	{
		get => _pExitThreshold.Value;
		set => _pExitThreshold.Value = value;
	}

	/// <summary>Divergence Threshold.</summary>
	public decimal DivergenceThreshold
	{
		get => _pDivergenceThreshold.Value;
		set => _pDivergenceThreshold.Value = value;
	}

	/// <summary>Stop Loss Percent.</summary>
	public decimal StopLossPercent
	{
		get => _pStopLossPercent.Value;
		set => _pStopLossPercent.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		if (Security is not null)
			yield return (Security, CandleType);
		if (!string.IsNullOrWhiteSpace(Security2Id))
			yield return (new Security { Id = Security2Id }, CandleType);
	}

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
		_primary.Clear();
		_secondary.Clear();
		_correlations.Clear();
		_secondaryTime = default;
		_pairTime = default;
		_previousA = default;
		_previousB = default;
		_wasLow = default;
		_cooldown = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		if (string.IsNullOrWhiteSpace(Security2Id) || string.Equals(Security.Id, Security2Id, StringComparison.OrdinalIgnoreCase))
			throw new InvalidOperationException("Two distinct securities are required.");
		base.OnStarted2(time);
		ResetState();
		_correlation = new Correlation { Length = CorrelationPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var secondary = SubscribeCandles(CandleType, security: new Security { Id = Security2Id });
		secondary.Bind(ProcessSecondaryCandle).Start();
		StartProtection(new Unit(0m, UnitTypes.Absolute), new Unit(StopLossPercent, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
		foreach (var field in new[] { Level1Fields.BestBidPrice, Level1Fields.BestAskPrice })
		{
			var quotes = new Subscription(DataType.Level1, Security);
			quotes.MarketData.BuildField = field;
			SubscribeLevel1(quotes).Start();
		}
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

	private static decimal CandleValue(IIndicator indicator, ICandleMessage candle)
	{
		var value = indicator.Process(candle);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private static decimal NumberValue(IIndicator indicator, decimal number, DateTime time)
	{
		var value = indicator.Process(number, time, true);
		return value.IsEmpty ? 0m : value.ToDecimal();
	}

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_primary[candle.OpenTime] = candle;
		TryProcessPair(candle.OpenTime);
	}

	private void ProcessSecondaryCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _secondaryTime)
			return;
		_secondaryTime = candle.OpenTime;
		_secondary[candle.OpenTime] = candle;
		TryProcessPair(candle.OpenTime);
	}

	private void PruneUnmatched()
	{
		var watermark = _lastTime < _secondaryTime ? _lastTime : _secondaryTime;
		foreach (var time in _primary.Keys.Where(t => t <= watermark).ToArray())
			_primary.Remove(time);
		foreach (var time in _secondary.Keys.Where(t => t <= watermark).ToArray())
			_secondary.Remove(time);
	}

	private void TryProcessPair(DateTime time)
	{
		if (!_primary.TryGetValue(time, out var a) || !_secondary.TryGetValue(time, out var b) || time <= _pairTime)
		{
			PruneUnmatched();
			return;
		}
		_primary.Remove(time);
		_secondary.Remove(time);
		PruneUnmatched();
		_pairTime = time;
		if (a.ClosePrice <= 0m || b.ClosePrice <= 0m)
			throw new InvalidOperationException("Paired closing prices must be positive.");
		var divergence = _previousA is decimal oldA && _previousB is decimal oldB
			? a.ClosePrice / oldA - b.ClosePrice / oldB : 0m;
		_previousA = a.ClosePrice;
		_previousB = b.ClosePrice;
		var result = _correlation.Process((a.ClosePrice, b.ClosePrice), time, true);
		if (!_correlation.IsFormed || result.IsEmpty)
			return;
		var correlation = result.ToDecimal();
		_correlations.Enqueue(correlation);
		if (_correlations.Count > LookbackPeriod)
			_correlations.Dequeue();
		if (_correlations.Count < LookbackPeriod)
			return;
		var mean = _correlations.Average();
		var sd = (decimal)Math.Sqrt((double)_correlations.Average(v => (v - mean) * (v - mean)));
		var z = sd > 0m ? (correlation - mean) / sd : 0m;
		var returned = _wasLow && z >= -DeviationThreshold;
		_wasLow = z < -DeviationThreshold;
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		if (Position != 0m)
		{
			var recovered = z >= -ExitThreshold;
			if (recovered || (Position > 0m ? divergence >= -DivergenceThreshold / 2m : divergence <= DivergenceThreshold / 2m))
			{
				ApplyTarget(0m);
				_cooldown = CooldownBars;
			}
			return;
		}
		if (cooling || !returned || sd <= 0m)
			return;
		var side = divergence <= -DivergenceThreshold ? 1 : divergence >= DivergenceThreshold ? -1 : 0;
		if (side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = CooldownBars;
		}
	}
}
