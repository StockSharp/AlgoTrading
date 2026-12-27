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

/// <summary>Altcoin Index Correlation strategy.</summary>
public class AltcoinIndexCorrelationStrategy : Strategy
{
	private readonly StrategyParam<int> _pFastEmaLength;
	private readonly StrategyParam<int> _pSlowEmaLength;
	private readonly StrategyParam<int> _pIndexFastEmaLength;
	private readonly StrategyParam<int> _pIndexSlowEmaLength;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<bool> _pIsIndexReferenceSkipped;
	private readonly StrategyParam<bool> _pIsInverseSignal;
	private readonly StrategyParam<Security> _pIndexSecurity;
	private ExponentialMovingAverage _mainFast, _mainSlow, _indexFast, _indexSlow;
	private DateTime _mainTime, _indexTime;
	private decimal _mainFastValue, _mainSlowValue, _indexFastValue, _indexSlowValue;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AltcoinIndexCorrelationStrategy()
	{
		_pFastEmaLength = Param(nameof(FastEmaLength), 47).SetDisplay("Fast EMA", "Fast EMA length", "EMA Settings")
			.SetOptimize(5, 50, 5);
		_pSlowEmaLength = Param(nameof(SlowEmaLength), 50).SetDisplay("Slow EMA", "Slow EMA length", "EMA Settings")
			.SetOptimize(10, 100, 5);
		_pIndexFastEmaLength = Param(nameof(IndexFastEmaLength), 47).SetDisplay("Index Fast EMA", "Fast EMA length for index", "Index Reference")

			.SetOptimize(10, 100, 5);
		_pIndexSlowEmaLength = Param(nameof(IndexSlowEmaLength), 50).SetDisplay("Index Slow EMA", "Slow EMA length for index", "Index Reference")

			.SetOptimize(10, 100, 5);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pIsIndexReferenceSkipped = Param(nameof(IsIndexReferenceSkipped), false).SetDisplay("Is Index Reference Skipped", "Is Index Reference Skipped", "Strategy");
		_pIsInverseSignal = Param(nameof(IsInverseSignal), false).SetDisplay("Is Inverse Signal", "Is Inverse Signal", "Strategy");
		_pIndexSecurity = Param(nameof(IndexSecurity), (Security)null).SetDisplay("Index Security", "Index Security", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Fast Ema Length.</summary>
	public int FastEmaLength
	{
		get => _pFastEmaLength.Value;
		set => _pFastEmaLength.Value = value;
	}

	/// <summary>Slow Ema Length.</summary>
	public int SlowEmaLength
	{
		get => _pSlowEmaLength.Value;
		set => _pSlowEmaLength.Value = value;
	}

	/// <summary>Index Fast Ema Length.</summary>
	public int IndexFastEmaLength
	{
		get => _pIndexFastEmaLength.Value;
		set => _pIndexFastEmaLength.Value = value;
	}

	/// <summary>Index Slow Ema Length.</summary>
	public int IndexSlowEmaLength
	{
		get => _pIndexSlowEmaLength.Value;
		set => _pIndexSlowEmaLength.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Is Index Reference Skipped.</summary>
	public bool IsIndexReferenceSkipped
	{
		get => _pIsIndexReferenceSkipped.Value;
		set => _pIsIndexReferenceSkipped.Value = value;
	}

	/// <summary>Is Inverse Signal.</summary>
	public bool IsInverseSignal
	{
		get => _pIsInverseSignal.Value;
		set => _pIsInverseSignal.Value = value;
	}

	/// <summary>Index Security.</summary>
	public Security IndexSecurity
	{
		get => _pIndexSecurity.Value;
		set => _pIndexSecurity.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
		=> Security is null ? [] : IsIndexReferenceSkipped || IndexSecurity is null ? [(Security, CandleType)] : [(Security, CandleType), (IndexSecurity, CandleType)];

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
		_mainTime = _indexTime = default;
		_mainFastValue = _mainSlowValue = _indexFastValue = _indexSlowValue = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		if (!IsIndexReferenceSkipped && (IndexSecurity is null || IndexSecurity.Id == Security.Id))
			throw new InvalidOperationException("A distinct reference security is required unless index confirmation is explicitly skipped.");
		_mainFast = new ExponentialMovingAverage { Length = FastEmaLength };
		_mainSlow = new ExponentialMovingAverage { Length = SlowEmaLength };
		_indexFast = new ExponentialMovingAverage { Length = IndexFastEmaLength };
		_indexSlow = new ExponentialMovingAverage { Length = IndexSlowEmaLength };
		if (!IsIndexReferenceSkipped)
			SubscribeCandles(CandleType, security: IndexSecurity).Bind(ProcessIndexCandle).Start();
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _mainFast);
			Plot(area, _mainSlow);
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

	private void ProcessCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastTime)
			return;
		_lastTime = candle.OpenTime;
		_mainFastValue = CandleValue(_mainFast, candle);
		_mainSlowValue = CandleValue(_mainSlow, candle);
		_mainTime = candle.OpenTime;
		TryTrade();
	}

	private void ProcessIndexCandle(ICandleMessage candle)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _indexTime)
			return;
		_indexFastValue = CandleValue(_indexFast, candle);
		_indexSlowValue = CandleValue(_indexSlow, candle);
		_indexTime = candle.OpenTime;
		TryTrade();
	}

	private void TryTrade()
	{
		if (!CanTrade || !_mainFast.IsFormed || !_mainSlow.IsFormed || !IsIndexReferenceSkipped && (!_indexFast.IsFormed || !_indexSlow.IsFormed || _indexTime != _mainTime))
			return;
		var direction = Math.Sign(_mainFastValue - _mainSlowValue);
		var reference = IsIndexReferenceSkipped ? direction : Math.Sign(_indexFastValue - _indexSlowValue) * (IsInverseSignal ? -1 : 1);
		if (direction != 0 && direction == reference && direction * Volume != Position)
			ApplyTarget(direction * Volume);
	}
}
