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

/// <summary>AI Volume strategy.</summary>
public class AiVolumeStrategy : Strategy
{
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pPriceEmaLength;
	private readonly StrategyParam<int> _pVolumeEmaLength;
	private readonly StrategyParam<decimal> _pVolumeMultiplier;
	private readonly StrategyParam<int> _pExitBars;
	private readonly StrategyParam<int> _pCooldownBars;
	private ExponentialMovingAverage _price, _volume;
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AiVolumeStrategy()
	{
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles to use", "General");
		_pPriceEmaLength = Param(nameof(PriceEmaLength), 50).SetGreaterThanZero()
			.SetDisplay("Price EMA Length", "Length for price EMA", "Parameters");
		_pVolumeEmaLength = Param(nameof(VolumeEmaLength), 20).SetGreaterThanZero()
			.SetDisplay("Volume EMA Length", "Length for volume EMA", "Parameters");
		_pVolumeMultiplier = Param(nameof(VolumeMultiplier), 2m).SetDisplay("Volume Multiplier", "Multiplier for volume spike detection", "Parameters");
		_pExitBars = Param(nameof(ExitBars), 5).SetGreaterThanZero()
			.SetDisplay("Exit Bars", "Exit position after this many bars", "Risk");
		_pCooldownBars = Param(nameof(CooldownBars), 15).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Price Ema Length.</summary>
	public int PriceEmaLength
	{
		get => _pPriceEmaLength.Value;
		set => _pPriceEmaLength.Value = value;
	}

	/// <summary>Volume Ema Length.</summary>
	public int VolumeEmaLength
	{
		get => _pVolumeEmaLength.Value;
		set => _pVolumeEmaLength.Value = value;
	}

	/// <summary>Volume Multiplier.</summary>
	public decimal VolumeMultiplier
	{
		get => _pVolumeMultiplier.Value;
		set => _pVolumeMultiplier.Value = value;
	}

	/// <summary>Exit Bars.</summary>
	public int ExitBars
	{
		get => _pExitBars.Value;
		set => _pExitBars.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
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
		_barIndex = -1;
		_entryIndex = -1;
		_peak = 0m;

	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_price = new ExponentialMovingAverage { Length = PriceEmaLength };
		_volume = new ExponentialMovingAverage { Length = VolumeEmaLength };
		if (ExitBars < 1 || VolumeMultiplier <= 0m)
			throw new InvalidOperationException("Positive volume and holding parameters are required.");
		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _price);
			Plot(CreateChartArea(), _volume);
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
		_barIndex++;
		var price = CandleValue(_price, candle);
		var volume = NumberValue(_volume, candle.TotalVolume, candle.OpenTime);
		if (!_price.IsFormed || !_volume.IsFormed)
			return;
		var spike = candle.TotalVolume > volume * VolumeMultiplier;
		var isBuy = spike && candle.ClosePrice > price && candle.ClosePrice > candle.OpenPrice;
		var isSell = spike && candle.ClosePrice < price && candle.ClosePrice < candle.OpenPrice;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = _entryIndex >= 0 && _barIndex - _entryIndex >= ExitBars;
		decimal? target = null;
		if (Position > 0m && (false || expired))
			target = 0m;
		if (Position < 0m && (false || expired))
			target = 0m;
		if (canEnter && Position == 0m)
		{
			if (isBuy && Position <= 0m)
				target = Volume;
			else if (isSell && Position >= 0m)
				target = -Volume;
		}
		if (target is decimal next && next != Position)
		{
			ApplyTarget(next);
			if (next != 0m)
			{
				_entryIndex = _barIndex;
				_peak = candle.ClosePrice;

			}
			_cooldown = CooldownBars;
		}
	}

}
