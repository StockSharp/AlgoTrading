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

/// <summary>CCI + EMA Strategy with Percentage or ATR TP/SL</summary>
public class CciEmaAtrTpSlStrategy : Strategy
{
	private readonly StrategyParam<int> _cciLength;
	private readonly StrategyParam<decimal> _oversold;
	private readonly StrategyParam<decimal> _overbought;
	private readonly StrategyParam<bool> _isEmaFilterEnabled;
	private readonly StrategyParam<int> _emaLength;
	private readonly StrategyParam<bool> _isRsiFilterEnabled;
	private readonly StrategyParam<int> _rsiLength;
	private readonly StrategyParam<decimal> _rsiOversold;
	private readonly StrategyParam<decimal> _rsiOverbought;
	private readonly StrategyParam<bool> _isAtrRisk;
	private readonly StrategyParam<int> _atrLength;
	private readonly StrategyParam<decimal> _atrMultiplier;
	private readonly StrategyParam<decimal> _stopLossPercent;
	private readonly StrategyParam<decimal> _rewardRiskRatio;
	private readonly StrategyParam<DataType> _candleType;
	private DateTime _lastTime;
	private Order _pending;
	private decimal _entryPrice, _filledPosition, _stopPrice, _targetPrice;
	private CommodityChannelIndex _cci;
	private ExponentialMovingAverage _ema;
	private RelativeStrengthIndex _rsi;
	private AverageTrueRange _atr;
	private decimal? _previousCci;
	private decimal _plannedDistance;

	/// <summary>Initializes the strategy parameters.</summary>
	public CciEmaAtrTpSlStrategy()
	{
		_cciLength = Param<int>(nameof(CciLength), 20).SetDisplay(nameof(CciLength), "Typical-price CCI window.", "Parameters");
		_oversold = Param<decimal>(nameof(Oversold), -100m).SetDisplay(nameof(Oversold), "CCI lower crossing level.", "Parameters");
		_overbought = Param<decimal>(nameof(Overbought), 100m).SetDisplay(nameof(Overbought), "CCI upper crossing level.", "Parameters");
		_isEmaFilterEnabled = Param<bool>(nameof(IsEmaFilterEnabled), true).SetDisplay(nameof(IsEmaFilterEnabled), "Require price on the entry side of EMA.", "Parameters");
		_emaLength = Param<int>(nameof(EmaLength), 200).SetDisplay(nameof(EmaLength), "EMA trend filter.", "Parameters");
		_isRsiFilterEnabled = Param<bool>(nameof(IsRsiFilterEnabled), false).SetDisplay(nameof(IsRsiFilterEnabled), "Require RSI in the corresponding extreme zone.", "Parameters");
		_rsiLength = Param<int>(nameof(RsiLength), 14).SetDisplay(nameof(RsiLength), "Wilder RSI length.", "Parameters");
		_rsiOversold = Param<decimal>(nameof(RsiOversold), 30m).SetDisplay(nameof(RsiOversold), "Long RSI filter threshold.", "Parameters");
		_rsiOverbought = Param<decimal>(nameof(RsiOverbought), 70m).SetDisplay(nameof(RsiOverbought), "Short RSI filter threshold.", "Parameters");
		_isAtrRisk = Param<bool>(nameof(IsAtrRisk), true).SetDisplay(nameof(IsAtrRisk), "Use frozen signal ATR instead of entry-price percentage.", "Parameters");
		_atrLength = Param<int>(nameof(AtrLength), 14).SetDisplay(nameof(AtrLength), "Wilder ATR length.", "Parameters");
		_atrMultiplier = Param<decimal>(nameof(AtrMultiplier), 1.5m).SetDisplay(nameof(AtrMultiplier), "ATR stop multiple.", "Parameters");
		_stopLossPercent = Param<decimal>(nameof(StopLossPercent), 1m).SetDisplay(nameof(StopLossPercent), "Percentage stop when ATR risk is disabled.", "Parameters");
		_rewardRiskRatio = Param<decimal>(nameof(RewardRiskRatio), 2m).SetDisplay(nameof(RewardRiskRatio), "Profit distance divided by initial stop distance.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var current = Position;
			if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition))
			{
				_entryPrice = trade.Trade.Price;
				ResetEntryLevels();
			}
			else if (Math.Abs(current) > Math.Abs(_filledPosition))
			{
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
				ResetEntryLevels();
			}
			_filledPosition = current;
		};
	}

	/// <summary>Typical-price CCI window.</summary>
	public int CciLength
	{
		get => _cciLength.Value;
		set => _cciLength.Value = value;
	}

	/// <summary>CCI lower crossing level.</summary>
	public decimal Oversold
	{
		get => _oversold.Value;
		set => _oversold.Value = value;
	}

	/// <summary>CCI upper crossing level.</summary>
	public decimal Overbought
	{
		get => _overbought.Value;
		set => _overbought.Value = value;
	}

	/// <summary>Require price on the entry side of EMA.</summary>
	public bool IsEmaFilterEnabled
	{
		get => _isEmaFilterEnabled.Value;
		set => _isEmaFilterEnabled.Value = value;
	}

	/// <summary>EMA trend filter.</summary>
	public int EmaLength
	{
		get => _emaLength.Value;
		set => _emaLength.Value = value;
	}

	/// <summary>Require RSI in the corresponding extreme zone.</summary>
	public bool IsRsiFilterEnabled
	{
		get => _isRsiFilterEnabled.Value;
		set => _isRsiFilterEnabled.Value = value;
	}

	/// <summary>Wilder RSI length.</summary>
	public int RsiLength
	{
		get => _rsiLength.Value;
		set => _rsiLength.Value = value;
	}

	/// <summary>Long RSI filter threshold.</summary>
	public decimal RsiOversold
	{
		get => _rsiOversold.Value;
		set => _rsiOversold.Value = value;
	}

	/// <summary>Short RSI filter threshold.</summary>
	public decimal RsiOverbought
	{
		get => _rsiOverbought.Value;
		set => _rsiOverbought.Value = value;
	}

	/// <summary>Use frozen signal ATR instead of entry-price percentage.</summary>
	public bool IsAtrRisk
	{
		get => _isAtrRisk.Value;
		set => _isAtrRisk.Value = value;
	}

	/// <summary>Wilder ATR length.</summary>
	public int AtrLength
	{
		get => _atrLength.Value;
		set => _atrLength.Value = value;
	}

	/// <summary>ATR stop multiple.</summary>
	public decimal AtrMultiplier
	{
		get => _atrMultiplier.Value;
		set => _atrMultiplier.Value = value;
	}

	/// <summary>Percentage stop when ATR risk is disabled.</summary>
	public decimal StopLossPercent
	{
		get => _stopLossPercent.Value;
		set => _stopLossPercent.Value = value;
	}

	/// <summary>Profit distance divided by initial stop distance.</summary>
	public decimal RewardRiskRatio
	{
		get => _rewardRiskRatio.Value;
		set => _rewardRiskRatio.Value = value;
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_entryPrice = _filledPosition = _stopPrice = _targetPrice = 0m;
		_cci = null; _ema = null; _rsi = null; _atr = null; _previousCci = null; _plannedDistance = 0m;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || CciLength < 2 || Oversold >= Overbought || EmaLength < 1 || RsiLength < 1 || RsiOversold <= 0m || RsiOverbought >= 100m || RsiOversold >= RsiOverbought || AtrLength < 1 || AtrMultiplier <= 0m || StopLossPercent <= 0m || RewardRiskRatio <= 0m)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");
		_cci = new() { Length = CciLength }; _ema = new() { Length = EmaLength }; _rsi = new() { Length = RsiLength }; _atr = new() { Length = AtrLength };
		base.OnStarted2(time);

		var candles = SubscribeCandles(CandleType);
		candles.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, candles);
			DrawOwnTrades(area);
			Plot(area, _ema);
			Plot(CreateChartArea(), _cci);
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
		var output = _cci.Process(new CandleIndicatorValue(_cci, candle));
		decimal? cci = _cci.IsFormed && !output.IsEmpty ? output.GetValue<decimal>() : null;
		var prior = _previousCci; _previousCci = cci;
		var ema = Read(_ema, candle.ClosePrice, candle.OpenTime); var rsi = Read(_rsi, candle.ClosePrice, candle.OpenTime);
		var atrValue = _atr.Process(new CandleIndicatorValue(_atr, candle)); decimal? atr = _atr.IsFormed ? atrValue.GetValue<decimal>() : null;
		if (!CanTrade()) return;
		if (Position != 0m)
		{
			var protectedExit = Position > 0m ? candle.LowPrice <= _stopPrice || candle.HighPrice >= _targetPrice : candle.HighPrice >= _stopPrice || candle.LowPrice <= _targetPrice;
			var oscillatorExit = cci is decimal current && prior is decimal previous
				&& (Position > 0m ? previous <= Overbought && current > Overbought : previous >= Oversold && current < Oversold);
			if (protectedExit || oscillatorExit) MoveTo(0m);
			return;
		}
		if (cci is not decimal value || prior is not decimal old || IsEmaFilterEnabled && ema is null || IsRsiFilterEnabled && rsi is null || IsAtrRisk && atr is null) return;
		var longSignal = old <= Oversold && value > Oversold && (!IsEmaFilterEnabled || candle.ClosePrice > ema) && (!IsRsiFilterEnabled || rsi < RsiOversold);
		var shortSignal = old >= Overbought && value < Overbought && (!IsEmaFilterEnabled || candle.ClosePrice < ema) && (!IsRsiFilterEnabled || rsi > RsiOverbought);
		if (!longSignal && !shortSignal) return;
		_plannedDistance = IsAtrRisk ? atr.Value * AtrMultiplier : 0m; MoveTo(longSignal ? Volume : -Volume);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private static decimal? Read(IIndicator indicator, decimal value, DateTime time)
	{
		var result = indicator.Process(new DecimalIndicatorValue(indicator, value, time) { IsFinal = true });
		return indicator.IsFormed ? result.GetValue<decimal>() : null;
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m)
			BuyMarket(change);
		else if (change < 0m)
			SellMarket(-change);
	}

	private void ResetEntryLevels()
	{
		var distance = IsAtrRisk ? _plannedDistance : _entryPrice * StopLossPercent / 100m; var side = Math.Sign(Position);
		_stopPrice = _entryPrice - side * distance; _targetPrice = _entryPrice + side * distance * RewardRiskRatio;
	}

}
