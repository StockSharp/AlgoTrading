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

/// <summary>Parabolic SAR Hurst Filter strategy.</summary>
public class ParabolicSarHurstStrategy : Strategy
{
	private readonly StrategyParam<decimal> _pSarAccelerationFactor;
	private readonly StrategyParam<decimal> _pSarMaxAccelerationFactor;
	private readonly StrategyParam<int> _pHurstPeriod;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pSignalCooldownBars;
	private int _cooldown;
	private ParabolicSar _sar;
	private HurstExponent _hurst;
	private bool? _previousAbove;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public ParabolicSarHurstStrategy()
	{
		_pSarAccelerationFactor = Param(nameof(SarAccelerationFactor), 0.02m)
			.SetRange(0.01m, 0.2m)
			.SetDisplay("SAR Acceleration Factor", "Initial acceleration factor for Parabolic SAR", "SAR Settings")

			.SetOptimize(0.01m, 0.1m, 0.01m);
		_pSarMaxAccelerationFactor = Param(nameof(SarMaxAccelerationFactor), 0.2m)
			.SetRange(0.05m, 0.5m)
			.SetDisplay("SAR Max Acceleration Factor", "Maximum acceleration factor for Parabolic SAR", "SAR Settings")

			.SetOptimize(0.1m, 0.3m, 0.05m);
		_pHurstPeriod = Param(nameof(HurstPeriod), 100)
			.SetRange(20, 200)
			.SetDisplay("Hurst Period", "Period for Hurst exponent calculation", "Hurst Settings")

			.SetOptimize(50, 150, 25);
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(5).TimeFrame())
			.SetDisplay("Candle Type", "Type of candles to use", "General");
		_pSignalCooldownBars = Param(nameof(SignalCooldownBars), 4)
			.SetNotNegative()
			.SetDisplay("Signal Cooldown Bars", "Closed candles to wait before a new SAR crossover entry", "General");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Sar Acceleration Factor.</summary>
	public decimal SarAccelerationFactor
	{
		get => _pSarAccelerationFactor.Value;
		set => _pSarAccelerationFactor.Value = value;
	}

	/// <summary>Sar Max Acceleration Factor.</summary>
	public decimal SarMaxAccelerationFactor
	{
		get => _pSarMaxAccelerationFactor.Value;
		set => _pSarMaxAccelerationFactor.Value = value;
	}

	/// <summary>Hurst Period.</summary>
	public int HurstPeriod
	{
		get => _pHurstPeriod.Value;
		set => _pHurstPeriod.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Signal Cooldown Bars.</summary>
	public int SignalCooldownBars
	{
		get => _pSignalCooldownBars.Value;
		set => _pSignalCooldownBars.Value = value;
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
		_cooldown = 0;
		_previousAbove = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_sar = new ParabolicSar { Acceleration = SarAccelerationFactor, AccelerationStep = SarAccelerationFactor, AccelerationMax = SarMaxAccelerationFactor };
		_hurst = new HurstExponent { Length = HurstPeriod };
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		StartProtection(new Unit(2m, UnitTypes.Percent), new Unit(1m, UnitTypes.Percent), useMarketOrders: true, isLocalStop: true);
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
			Plot(area, _sar);
			Plot(CreateChartArea(), _hurst);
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
		var sar = _sar.Process(candle);
		var hurst = _hurst.Process(candle);
		if (!_sar.IsFormed || !_hurst.IsFormed || sar.IsEmpty || hurst.IsEmpty)
			return;
		var above = candle.ClosePrice > sar.ToDecimal();
		var previous = _previousAbove;
		_previousAbove = above;
		if (previous is null)
			return;
		var persistent = hurst.ToDecimal() > .55m;
		TradeSignals(persistent && !previous.Value && above, persistent && previous.Value && !above, !persistent, !persistent);
	}

	private void TradeSignals(bool buy, bool sell, bool closeLong, bool closeShort)
	{
		var cooling = _cooldown > 0;
		if (cooling)
			_cooldown--;
		if (!CanTrade)
			return;
		var side = buy ? 1 : sell ? -1 : 0;
		if (!cooling && side != 0 && Math.Sign(Position) != side)
		{
			ApplyTarget(side * Volume);
			_cooldown = SignalCooldownBars;
			return;
		}
		if (Position != 0m)
		{
			if (Position > 0m ? closeLong : closeShort)
			{
				ApplyTarget(0m);
				_cooldown = SignalCooldownBars;
			}
		}
		else if (!cooling && side != 0)
		{
			ApplyTarget(side * Volume);
			_cooldown = SignalCooldownBars;
		}
	}

}
