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

/// <summary>Ao Ac Trading Zones strategy.</summary>
public class AoAcTradingZonesStrategy : Strategy
{
	private readonly StrategyParam<int> _pEmaLength;
	private readonly StrategyParam<int> _pCooldownBars;
	private readonly StrategyParam<DataType> _pCandleType;
	private readonly StrategyParam<int> _pTeethLength;
	private readonly StrategyParam<int> _pTeethShift;
	private readonly StrategyParam<int> _pAoFastLength;
	private readonly StrategyParam<int> _pAoSlowLength;
	private readonly StrategyParam<int> _pAcLength;
	private readonly StrategyParam<int> _pFractalLength;
	private readonly StrategyParam<int> _pMaxPyramids;
	private readonly Queue<decimal> _teethValues = new();
	private readonly Queue<ICandleMessage> _fractals = new();
	private SimpleMovingAverage _ac;
	private decimal? _previousAo, _previousAc, _lastHigh, _previousHigh, _lastLow, _previousLow, _stop;
	private int _green, _layers, _cooldown;
	private ExponentialMovingAverage _ema;
	private SmoothedMovingAverage _teeth;
	private SimpleMovingAverage _aoFast;
	private SimpleMovingAverage _aoSlow;
	private DateTime _lastTime;
	private Order _pendingOrder;

	/// <summary>Initializes the strategy parameters.</summary>
	public AoAcTradingZonesStrategy()
	{
		_pEmaLength = Param(nameof(EmaLength), 50).SetDisplay("EMA Length", "EMA trend filter period", "Settings");
		_pCooldownBars = Param(nameof(CooldownBars), 350).SetDisplay("Cooldown Bars", "Bars between trades", "Trading");
		_pCandleType = Param(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay("Candle Type", "Type of candles", "General");
		_pTeethLength = Param(nameof(TeethLength), 8).SetDisplay("Teeth Length", "Teeth Length", "Strategy");
		_pTeethShift = Param(nameof(TeethShift), 5).SetDisplay("Teeth Shift", "Teeth Shift", "Strategy");
		_pAoFastLength = Param(nameof(AoFastLength), 5).SetDisplay("Ao Fast Length", "Ao Fast Length", "Strategy");
		_pAoSlowLength = Param(nameof(AoSlowLength), 34).SetDisplay("Ao Slow Length", "Ao Slow Length", "Strategy");
		_pAcLength = Param(nameof(AcLength), 5).SetDisplay("Ac Length", "Ac Length", "Strategy");
		_pFractalLength = Param(nameof(FractalLength), 2).SetDisplay("Fractal Length", "Fractal Length", "Strategy");
		_pMaxPyramids = Param(nameof(MaxPyramids), 5).SetDisplay("Max Pyramids", "Max Pyramids", "Strategy");
		OrderRegistering += order => _pendingOrder = order;
	}

	/// <summary>Ema Length.</summary>
	public int EmaLength
	{
		get => _pEmaLength.Value;
		set => _pEmaLength.Value = value;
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

	/// <summary>Teeth Length.</summary>
	public int TeethLength
	{
		get => _pTeethLength.Value;
		set => _pTeethLength.Value = value;
	}

	/// <summary>Teeth Shift.</summary>
	public int TeethShift
	{
		get => _pTeethShift.Value;
		set => _pTeethShift.Value = value;
	}

	/// <summary>Ao Fast Length.</summary>
	public int AoFastLength
	{
		get => _pAoFastLength.Value;
		set => _pAoFastLength.Value = value;
	}

	/// <summary>Ao Slow Length.</summary>
	public int AoSlowLength
	{
		get => _pAoSlowLength.Value;
		set => _pAoSlowLength.Value = value;
	}

	/// <summary>Ac Length.</summary>
	public int AcLength
	{
		get => _pAcLength.Value;
		set => _pAcLength.Value = value;
	}

	/// <summary>Fractal Length.</summary>
	public int FractalLength
	{
		get => _pFractalLength.Value;
		set => _pFractalLength.Value = value;
	}

	/// <summary>Max Pyramids.</summary>
	public int MaxPyramids
	{
		get => _pMaxPyramids.Value;
		set => _pMaxPyramids.Value = value;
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
		_teethValues.Clear();
		_fractals.Clear();
		_previousAo = _previousAc = _lastHigh = _previousHigh = _lastLow = _previousLow = _stop = null;
		_green = _layers = _cooldown = 0;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (Security is null || CandleType?.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("A security and a positive candle time frame are required.");
		base.OnStarted2(time);
		ResetState();
		_ema = new ExponentialMovingAverage { Length = EmaLength };
		_teeth = new SmoothedMovingAverage { Length = TeethLength };
		_aoFast = new SimpleMovingAverage { Length = AoFastLength };
		_aoSlow = new SimpleMovingAverage { Length = AoSlowLength };
		_ac = new SimpleMovingAverage { Length = AcLength };
		if (TeethShift < 0 || FractalLength < 1 || MaxPyramids is < 1 or > 5 || CooldownBars < 0)
			throw new InvalidOperationException("Invalid teeth shift, fractal radius, pyramid count or cooldown.");
		var subscription = SubscribeCandles(CandleType);
		subscription.Bind(ProcessCandle).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, subscription);
			DrawOwnTrades(area);
			Plot(area, _ema);
			Plot(area, _teeth);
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
		var ema = CandleValue(_ema, candle);
		var teeth = NumberValue(_teeth, (candle.HighPrice + candle.LowPrice) / 2m, candle.OpenTime);
		var aoFast = NumberValue(_aoFast, (candle.HighPrice + candle.LowPrice) / 2m, candle.OpenTime);
		var aoSlow = NumberValue(_aoSlow, (candle.HighPrice + candle.LowPrice) / 2m, candle.OpenTime);
		if (_teeth.IsFormed)
		{
			_teethValues.Enqueue(teeth);
			if (_teethValues.Count > TeethShift + 1)
				_teethValues.Dequeue();
		}
		_fractals.Enqueue(candle);
		if (_fractals.Count > FractalLength * 2 + 1)
			_fractals.Dequeue();
		if (_fractals.Count == FractalLength * 2 + 1)
		{
			var bars = _fractals.ToArray();
			var pivot = bars[FractalLength];
			var around = bars.Where((_, index) => index != FractalLength).ToArray();
			if (around.All(bar => pivot.HighPrice > bar.HighPrice))
			{
				_previousHigh = _lastHigh;
				_lastHigh = pivot.HighPrice;
			}
			if (around.All(bar => pivot.LowPrice < bar.LowPrice))
			{
				_previousLow = _lastLow;
				_lastLow = pivot.LowPrice;
			}
		}
		var ao = aoFast - aoSlow;
		var ac = _aoFast.IsFormed && _aoSlow.IsFormed ? ao - NumberValue(_ac, ao, candle.OpenTime) : 0m;
		var previousAo = _previousAo;
		var previousAc = _previousAc;
		if (_aoFast.IsFormed && _aoSlow.IsFormed)
			_previousAo = ao;
		if (_ac.IsFormed)
			_previousAc = ac;
		if (!_ema.IsFormed || !_teeth.IsFormed || !_aoFast.IsFormed || !_aoSlow.IsFormed)
			return;
		if (_teethValues.Count <= TeethShift || previousAo is null || previousAc is null)
			return;
		var isGreen = candle.ClosePrice > _teethValues.Peek() && candle.ClosePrice > ema && ao > previousAo && ac > previousAc;
		_green = isGreen ? _green + 1 : 0;
		if (_cooldown > 0)
			_cooldown--;
		if (!CanTrade)
			return;
		var bearish = _lastHigh < _previousHigh && _lastLow < _previousLow;
		if (Position > 0m && (bearish || _stop is decimal stop && candle.ClosePrice < stop))
		{
			ApplyTarget(0m);
			_cooldown = CooldownBars;
			_layers = 0;
			_stop = null;
			return;
		}
		if (Position > 0m && _green == 5)
			_stop = Math.Max(_stop ?? decimal.MinValue, candle.LowPrice);
		if (_green < 2 || _layers >= MaxPyramids || Position == 0m && _cooldown > 0)
			return;
		if (Position == 0m)
			_layers = 0;
		ApplyTarget(Position + Volume);
		_layers++;
	}

}
