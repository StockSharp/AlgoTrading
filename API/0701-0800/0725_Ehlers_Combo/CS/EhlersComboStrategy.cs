namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Ehlers Combo trading rules.</summary>
public class EhlersComboStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _length;
	private readonly StrategyParam<int> _rmsLength;
	private readonly StrategyParam<decimal> _snrThreshold;
	private readonly StrategyParam<int> _exitLength;
	private DateTime _lastTime;
	private Order _pending;
	private decimal _hp1, _hp2, _trend1, _trend2, _osc1, _osc2, _fish;
	private int _barsHeld;
	private decimal _clockPosition;

	/// <summary>Initializes the strategy parameters.</summary>
	public EhlersComboStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_length = Param<int>(nameof(Length), 20).SetDisplay(nameof(Length), "Length calculation length.", "Parameters");
		_rmsLength = Param<int>(nameof(RmsLength), 10).SetDisplay(nameof(RmsLength), "RmsLength calculation length.", "Parameters");
		_snrThreshold = Param<decimal>(nameof(SnrThreshold), 1m).SetDisplay(nameof(SnrThreshold), "SnrThreshold threshold.", "Parameters");
		_exitLength = Param<int>(nameof(ExitLength), 5).SetDisplay(nameof(ExitLength), "ExitLength calculation length.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, _) => { if (Math.Sign(Position) != Math.Sign(_clockPosition)) _barsHeld = 0; _clockPosition = Position; };
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Length calculation length.</summary>
	public int Length
	{
		get => _length.Value;
		set => _length.Value = value;
	}

	/// <summary>RmsLength calculation length.</summary>
	public int RmsLength
	{
		get => _rmsLength.Value;
		set => _rmsLength.Value = value;
	}

	/// <summary>SnrThreshold threshold.</summary>
	public decimal SnrThreshold
	{
		get => _snrThreshold.Value;
		set => _snrThreshold.Value = value;
	}

	/// <summary>ExitLength calculation length.</summary>
	public int ExitLength
	{
		get => _exitLength.Value;
		set => _exitLength.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_hp1 = _hp2 = _trend1 = _trend2 = _osc1 = _osc2 = _fish = _clockPosition = 0m; _barsHeld = 0;
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || Length < 4 || RmsLength < 2 || SnrThreshold < 0m || ExitLength < 1)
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
		var prices = Window("price", candle.ClosePrice, 3); if (prices.Count < 3) { _trend2 = _trend1; _trend1 = candle.ClosePrice; return; }
		var angle = Math.PI * Math.Sqrt(2d) / Length; var highAngle = .707d * 2d * Math.PI / Length;
		var highAlpha = Convert.ToDecimal((Math.Cos(highAngle) + Math.Sin(highAngle) - 1d) / Math.Cos(highAngle));
		var hp = (1m - highAlpha / 2m) * (1m - highAlpha / 2m) * (prices[2] - 2m * prices[1] + prices[0]) + 2m * (1m - highAlpha) * _hp1 - (1m - highAlpha) * (1m - highAlpha) * _hp2;
		var decycler = candle.ClosePrice - hp; _hp2 = _hp1; _hp1 = hp;
		var alpha = 2m / (Length + 1m); var trend = (alpha - alpha * alpha / 4m) * prices[2] + alpha * alpha / 2m * prices[1] - (alpha - 3m * alpha * alpha / 4m) * prices[0] + 2m * (1m - alpha) * _trend1 - (1m - alpha) * (1m - alpha) * _trend2;
		var trigger = 2m * trend - _trend2; _trend2 = _trend1; _trend1 = trend;
		var derivative = prices[2] - prices[0]; var squares = Window("rms", derivative * derivative, RmsLength); var decycles = Window("decycle", decycler, RmsLength); var noise = Window("noise", hp * hp, RmsLength);
		if (squares.Count < RmsLength) return;
		var rms = Math.Sqrt((double)squares.Average()); var fish = rms == 0d ? 0m : Convert.ToDecimal(Math.Tanh((double)derivative / rms));
		var a = Convert.ToDecimal(Math.Exp(-angle)); var c2 = Convert.ToDecimal(2d * Math.Exp(-angle) * Math.Cos(angle)); var c3 = -a * a;
		var oscillator = (1m - c2 - c3) * (fish + _fish) / 2m + c2 * _osc1 + c3 * _osc2; _osc2 = _osc1; _osc1 = oscillator; _fish = fish;
		var signalVariance = decycles.Sum(v => (v - decycles.Average()) * (v - decycles.Average())) / decycles.Count; var noiseVariance = noise.Average(); var snr = noiseVariance == 0m ? signalVariance > 0m ? decimal.MaxValue : 0m : signalVariance / noiseVariance;
		if (Position != 0m) _barsHeld++;
		if (!CanTrade()) return;
		if (Position != 0m && _barsHeld >= ExitLength && (Position > 0m && trigger < trend || Position < 0m && trigger > trend)) MoveTo(0m);
		else if (snr >= SnrThreshold && oscillator > 0m && candle.ClosePrice > decycler && trigger > trend && Position <= 0m) MoveTo(Volume);
		else if (snr >= SnrThreshold && oscillator < 0m && candle.ClosePrice < decycler && trigger < trend && Position >= 0m) MoveTo(-Volume);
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

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

}
