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

/// <summary>Alligator Ma Trend Catcher strategy.</summary>
public class AlligatorMaTrendCatcherStrategy : Strategy
{
	private readonly StrategyParam<int> _pJawLength;
	private readonly StrategyParam<int> _pTeethLength;
	private readonly StrategyParam<int> _pLipsLength;
	private readonly StrategyParam<int> _pTrendlineLength;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<int> _pJawShift;
	private readonly StrategyParam<int> _pTeethShift;
	private readonly StrategyParam<int> _pLipsShift;
	private SmoothedMovingAverage _jaw, _teeth, _lips;
	private ExponentialMovingAverage _trend;
	private readonly List<decimal> _jawValues = [], _teethValues = [], _lipsValues = [];
	private int _cooldown;
	private int _barIndex;
	private int _entryIndex;
	private decimal _peak;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AlligatorMaTrendCatcherStrategy()
	{
		_pJawLength = Param(nameof(JawLength), 13).SetGreaterThanZero()
			.SetDisplay("Jaw Length", "Length of jaw SMA", "Alligator");
		_pTeethLength = Param(nameof(TeethLength), 8).SetGreaterThanZero()
			.SetDisplay("Teeth Length", "Length of teeth SMA", "Alligator");
		_pLipsLength = Param(nameof(LipsLength), 5).SetGreaterThanZero()
			.SetDisplay("Lips Length", "Length of lips SMA", "Alligator");
		_pTrendlineLength = Param(nameof(TrendlineLength), 200).SetGreaterThanZero()
			.SetDisplay("EMA Length", "Length of the EMA trendline", "Trendline");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(30).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pCooldownBars = Param(nameof(CooldownBars), 30).SetDisplay("Cooldown Bars", "Bars between trades", "Risk");
		_pJawShift = Param(nameof(JawShift), 8).SetDisplay("Jaw Shift", "Jaw Shift", "Strategy");
		_pTeethShift = Param(nameof(TeethShift), 5).SetDisplay("Teeth Shift", "Teeth Shift", "Strategy");
		_pLipsShift = Param(nameof(LipsShift), 3).SetDisplay("Lips Shift", "Lips Shift", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Jaw Length.</summary>
	public int JawLength
	{
		get => _pJawLength.Value;
		set => _pJawLength.Value = value;
	}

	/// <summary>Teeth Length.</summary>
	public int TeethLength
	{
		get => _pTeethLength.Value;
		set => _pTeethLength.Value = value;
	}

	/// <summary>Lips Length.</summary>
	public int LipsLength
	{
		get => _pLipsLength.Value;
		set => _pLipsLength.Value = value;
	}

	/// <summary>Trendline Length.</summary>
	public int TrendlineLength
	{
		get => _pTrendlineLength.Value;
		set => _pTrendlineLength.Value = value;
	}

	/// <summary>Candle Type.</summary>
	public DataType CandleType
	{
		get => _pCandleType.Value;
		set => _pCandleType.Value = value;
	}

	/// <summary>Cooldown Bars.</summary>
	public int CooldownBars
	{
		get => _pCooldownBars.Value;
		set => _pCooldownBars.Value = value;
	}

	/// <summary>Jaw Shift.</summary>
	public int JawShift
	{
		get => _pJawShift.Value;
		set => _pJawShift.Value = value;
	}

	/// <summary>Teeth Shift.</summary>
	public int TeethShift
	{
		get => _pTeethShift.Value;
		set => _pTeethShift.Value = value;
	}

	/// <summary>Lips Shift.</summary>
	public int LipsShift
	{
		get => _pLipsShift.Value;
		set => _pLipsShift.Value = value;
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
		_jawValues.Clear();
		_teethValues.Clear();
		_lipsValues.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_jaw = new SmoothedMovingAverage { Length = JawLength };
		_teeth = new SmoothedMovingAverage { Length = TeethLength };
		_lips = new SmoothedMovingAverage { Length = LipsLength };
		_trend = new ExponentialMovingAverage { Length = TrendlineLength };
		if (JawShift < 0 || TeethShift < 0 || LipsShift < 0)
			throw new InvalidOperationException("Alligator shifts cannot be negative.");
		if (CooldownBars < 0)
			throw new InvalidOperationException("The cooldown cannot be negative.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _jaw);
			Plot(area, _teeth);
			Plot(area, _lips);
			Plot(area, _trend);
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
		var median = (candle.HighPrice + candle.LowPrice) / 2m;
		var jawValue = NumberValue(_jaw, median, candle.OpenTime);
		var teethValue = NumberValue(_teeth, median, candle.OpenTime);
		var lipsValue = NumberValue(_lips, median, candle.OpenTime);
		var trend = CandleValue(_trend, candle);
		if (_jaw.IsFormed)
			_jawValues.Add(jawValue);
		if (_teeth.IsFormed)
			_teethValues.Add(teethValue);
		if (_lips.IsFormed)
			_lipsValues.Add(lipsValue);
		if (_jawValues.Count > JawShift + 1)
			_jawValues.RemoveAt(0);
		if (_teethValues.Count > TeethShift + 1)
			_teethValues.RemoveAt(0);
		if (_lipsValues.Count > LipsShift + 1)
			_lipsValues.RemoveAt(0);
		if (_jawValues.Count <= JawShift || _teethValues.Count <= TeethShift || _lipsValues.Count <= LipsShift || !_trend.IsFormed)
			return;
		var jaw = _jawValues[^ (JawShift + 1)];
		var teeth = _teethValues[^ (TeethShift + 1)];
		var lips = _lipsValues[^ (LipsShift + 1)];
		var up = lips > teeth && teeth > jaw;
		var down = lips < teeth && teeth < jaw;
		var isBuy = up && candle.ClosePrice > trend;
		var isSell = down && candle.ClosePrice < trend;
		if (_cooldown > 0)
			_cooldown--;
		var canEnter = _cooldown == 0;
		if (!CanTrade)
			return;
		if (Position > 0m)
			_peak = Math.Max(_peak, candle.ClosePrice);
		var expired = false;
		decimal? target = null;
		if (Position > 0m && (down || expired || isSell))
			target = 0m;
		if (Position < 0m && (up || expired || isBuy))
			target = 0m;
		if (canEnter)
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
