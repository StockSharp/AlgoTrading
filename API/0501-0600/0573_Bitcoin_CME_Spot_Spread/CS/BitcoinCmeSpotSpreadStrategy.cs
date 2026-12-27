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

/// <summary>Trades paired futures-minus-spot Bollinger deviations with four cumulative profit levels and a holding limit.</summary>
public class BitcoinCmeSpotSpreadStrategy : Strategy
{
	private readonly StrategyParam<Security> _spotSecurity;
	private readonly StrategyParam<int> _length;
	private readonly StrategyParam<decimal> _bandMultiplier;
	private readonly StrategyParam<int> _maxHoldBars;
	private readonly StrategyParam<decimal> _takeProfitStepPercent;
	private readonly StrategyParam<DataType> _candleType;
	private readonly Dictionary<DateTime, decimal> _futureCloses = new();
	private readonly Dictionary<DateTime, decimal> _spotCloses = new();
	private readonly Queue<decimal> _spreads = new();
	private DateTime _lastPair;
	private IChartLineElement _spreadLine;
	private int _barIndex, _entryBar, _stage;
	private decimal _entryPrice, _entryVolume, _filledPosition;
	private Order _pending;

	/// <summary>Distinct BTC spot leg quoted in the same currency as the futures price.</summary>
	public Security SpotSecurity
	{
		get => _spotSecurity.Value;
		set => _spotSecurity.Value = value;
	}

	/// <summary>Number of preceding paired spreads in the Bollinger window.</summary>
	public int Length
	{
		get => _length.Value;
		set => _length.Value = value;
	}

	/// <summary>Positive population-deviation band multiplier.</summary>
	public decimal BandMultiplier
	{
		get => _bandMultiplier.Value;
		set => _bandMultiplier.Value = value;
	}

	/// <summary>Matched source bars allowed after the first entry fill.</summary>
	public int MaxHoldBars
	{
		get => _maxHoldBars.Value;
		set => _maxHoldBars.Value = value;
	}

	/// <summary>Entry-price percentage step for four cumulative quarter exits.</summary>
	public decimal TakeProfitStepPercent
	{
		get => _takeProfitStepPercent.Value;
		set => _takeProfitStepPercent.Value = value;
	}

	/// <summary>Identical finished time-frame candles for both price legs.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Initializes the strategy parameters.</summary>
	public BitcoinCmeSpotSpreadStrategy()
	{
		_spotSecurity = Param<Security>(nameof(SpotSecurity), null).SetDisplay(nameof(SpotSecurity), "Distinct BTC spot leg quoted in the same currency as the futures price.", "Parameters");
		_length = Param<int>(nameof(Length), 20).SetDisplay(nameof(Length), "Number of preceding paired spreads in the Bollinger window.", "Parameters");
		_bandMultiplier = Param<decimal>(nameof(BandMultiplier), 2m).SetDisplay(nameof(BandMultiplier), "Positive population-deviation band multiplier.", "Parameters");
		_maxHoldBars = Param<int>(nameof(MaxHoldBars), 100).SetDisplay(nameof(MaxHoldBars), "Matched source bars allowed after the first entry fill.", "Parameters");
		_takeProfitStepPercent = Param<decimal>(nameof(TakeProfitStepPercent), 1m).SetDisplay(nameof(TakeProfitStepPercent), "Entry-price percentage step for four cumulative quarter exits.", "Parameters");
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Identical finished time-frame candles for both price legs.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) =>
		{
			var current = Position;
			if (current != 0m && Math.Sign(current) != Math.Sign(_filledPosition))
			{
				_entryPrice = trade.Trade.Price;
				_entryVolume = Math.Abs(current);
				_entryBar = _barIndex;
				_stage = 0;
			}
			else if (Math.Abs(current) > Math.Abs(_filledPosition))
			{
				_entryPrice = (_entryPrice * Math.Abs(_filledPosition) + trade.Trade.Price * trade.Trade.Volume) / Math.Abs(current);
				_entryVolume = Math.Abs(current);
			}
			_filledPosition = current;
		};
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		if (Security is null || SpotSecurity is null || string.Equals(Security.Id, SpotSecurity.Id, StringComparison.OrdinalIgnoreCase))
			throw new InvalidOperationException("Distinct futures Security and SpotSecurity are required; one price cannot represent both legs.");
		return [(Security, CandleType), (SpotSecurity, CandleType)];
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_spreadLine = null;
		_futureCloses.Clear(); _spotCloses.Clear(); _spreads.Clear();
		_lastPair = default; _barIndex = _entryBar = _stage = 0;
		_entryPrice = _entryVolume = _filledPosition = 0m; _pending = null;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		GetWorkingSecurities().ToArray();
		if (Length < 2 || BandMultiplier <= 0m || MaxHoldBars <= 0 || TakeProfitStepPercent <= 0m
			|| CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero)
			throw new InvalidOperationException("At least two paired observations, positive bands, holding limit, profit step and candle interval are required.");
		base.OnStarted2(time);
		var futures = SubscribeCandles(CandleType, true, Security);
		futures.Bind(candle => ProcessLeg(candle, _futureCloses)).Start();
		SubscribeCandles(CandleType, true, SpotSecurity).Bind(candle => ProcessLeg(candle, _spotCloses)).Start();
		var area = CreateChartArea();
		if (area is not null)
		{
			DrawCandles(area, futures);
			DrawOwnTrades(area);
			_spreadLine = area.Chart.CreateLineElement();
			_spreadLine.FullTitle = "Futures - spot";
			area.Chart.AddElement(CreateChartArea(), _spreadLine);
		}
	}

	private void ProcessLeg(ICandleMessage candle, Dictionary<DateTime, decimal> closes)
	{
		if (candle.State != CandleStates.Finished || candle.OpenTime <= _lastPair) return;
		if (candle.ClosePrice <= 0m) throw new InvalidOperationException("Both leg closes must be positive.");
		closes[candle.OpenTime] = candle.ClosePrice;
		if (_futureCloses.TryGetValue(candle.OpenTime, out var future) && _spotCloses.TryGetValue(candle.OpenTime, out var spot))
		{
			_lastPair = candle.OpenTime;
			foreach (var key in _futureCloses.Keys.Where(key => key <= _lastPair).ToArray()) _futureCloses.Remove(key);
			foreach (var key in _spotCloses.Keys.Where(key => key <= _lastPair).ToArray()) _spotCloses.Remove(key);
			ProcessPair(future, spot);
		}
		if (closes.Count > 1024) closes.Remove(closes.Keys.Min());
	}

	private void ProcessPair(decimal future, decimal spot)
	{
		_barIndex++;
		var spread = future - spot;
		if (_spreadLine is not null)
		{
			var chart = GetChart();
			var data = chart.CreateData();
			data.Group(_lastPair).Add(_spreadLine, (double)spread, double.NaN);
			chart.Draw(data);
		}
		decimal? mean = null, deviation = null;
		if (_spreads.Count == Length)
		{
			mean = _spreads.Average();
			deviation = (decimal)Math.Sqrt((double)_spreads.Average(value => (value - mean.Value) * (value - mean.Value)));
		}
		_spreads.Enqueue(spread);
		while (_spreads.Count > Length) _spreads.Dequeue();
		if (!IsFormedAndOnlineAndAllowTrading()
			|| _pending is not null && _pending.State is not (OrderStates.Done or OrderStates.Failed))
			return;
		if (Position != 0m)
		{
			if (_barIndex - _entryBar >= MaxHoldBars) { MoveTo(0m); return; }
			var gain = (future - _entryPrice) * Math.Sign(Position) / _entryPrice * 100m;
			var reached = (int)Math.Clamp(decimal.Floor(gain / TakeProfitStepPercent), 0m, 4m);
			if (reached > _stage)
			{
				var step = Security.VolumeStep ?? 1m;
				var remaining = decimal.Floor(_entryVolume * (4 - reached) / 4m / step) * step;
				if (remaining < Math.Abs(Position))
				{
					_stage = reached;
					MoveTo(Math.Sign(Position) * remaining);
				}
			}
			return;
		}
		if (mean is not decimal average || deviation is not decimal sd || sd <= 0m) return;
		if (spread < average - BandMultiplier * sd) MoveTo(Volume);
		else if (spread > average + BandMultiplier * sd) MoveTo(-Volume);
	}

	private void MoveTo(decimal target)
	{
		var change = target - Position;
		if (change > 0m) BuyMarket(change);
		else if (change < 0m) SellMarket(-change);
	}
}
