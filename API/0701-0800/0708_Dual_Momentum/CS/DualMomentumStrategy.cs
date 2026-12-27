namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Dual Momentum trading rules.</summary>
public class DualMomentumStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _period;
	private readonly StrategyParam<Security> _safeSecurity;
	private DateTime _lastTime;
	private Order _pending;
	private readonly Dictionary<SecurityId, ICandleMessage> _latest = new();
	private decimal _riskyPosition;
	private decimal _safePosition;

	/// <summary>Initializes the strategy parameters.</summary>
	public DualMomentumStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(30).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_period = Param<int>(nameof(Period), 12).SetDisplay(nameof(Period), "Period calculation length.", "Parameters");
		_safeSecurity = Param<Security>(nameof(SafeSecurity), null).SetDisplay(nameof(SafeSecurity), "Required external published input; no price proxy is selected automatically.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, trade) => { var delta = trade.Trade.Volume * (trade.Order.Side == Sides.Buy ? 1m : -1m); if (trade.Order.Security.Id == Security.Id) _riskyPosition += delta; else if (trade.Order.Security.Id == SafeSecurity.Id) _safePosition += delta; };
	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>Period calculation length.</summary>
	public int Period
	{
		get => _period.Value;
		set => _period.Value = value;
	}

	/// <summary>Required external published input; no price proxy is selected automatically.</summary>
	public Security SafeSecurity
	{
		get => _safeSecurity.Value;
		set => _safeSecurity.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		RequireInput(); return [(Security, CandleType), (SafeSecurity, CandleType)];
	}

	private void RequireInput()
	{
		if (SafeSecurity is null || Security is null || string.IsNullOrWhiteSpace(SafeSecurity.Id) || string.Equals(SafeSecurity.Id, Security.Id, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("A distinct external published input security is required.");
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		_latest.Clear();
		_riskyPosition = _safePosition = 0m;
		_windows.Clear();
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || Period < 1)
			throw new InvalidOperationException("A positive time-frame interval and valid strategy parameters are required.");

		base.OnStarted2(time);

		RequireInput();
		SubscribeCandles(CandleType, true, SafeSecurity).Bind(ProcessCandle).Start();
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
		if (candle.State != CandleStates.Finished || _latest.TryGetValue(candle.SecurityId, out var old) && candle.OpenTime <= old.OpenTime) return;
		_latest[candle.SecurityId] = candle;
		if (!_latest.TryGetValue(Security.Id.ToSecurityId(), out var primary) || !_latest.TryGetValue(SafeSecurity.Id.ToSecurityId(), out var external)
			|| primary.OpenTime != external.OpenTime || primary.OpenTime <= _lastTime) return;
		_lastTime = primary.OpenTime;
		var risky = Window("risky", primary.ClosePrice, Period + 1); var safe = Window("safe", external.ClosePrice, Period + 1);
		if (risky.Count < Period + 1 || risky[0] <= 0m || safe[0] <= 0m || !CanTrade()) return;
		var riskyMomentum = primary.ClosePrice / risky[0] - 1m; var safeMomentum = external.ClosePrice / safe[0] - 1m; var chooseRisky = riskyMomentum > 0m && riskyMomentum > safeMomentum;
		if (chooseRisky && _safePosition > 0m) SellMarket(_safePosition, SafeSecurity);
		else if (!chooseRisky && _riskyPosition > 0m) SellMarket(_riskyPosition, Security);
		else if (chooseRisky && _riskyPosition == 0m && _safePosition == 0m) BuyMarket(Volume, Security);
		else if (!chooseRisky && _safePosition == 0m && _riskyPosition == 0m) BuyMarket(Volume, SafeSecurity);
	}

	private bool CanTrade()
		=> IsFormedAndOnlineAndAllowTrading() && (_pending is null || _pending.State is OrderStates.Done or OrderStates.Failed);

	private readonly Dictionary<string, List<decimal>> _windows = new();

	private List<decimal> Window(string key, decimal value, int length)
	{
		if (!_windows.TryGetValue(key, out var values)) _windows.Add(key, values = []);
		values.Add(value); if (values.Count > length) values.RemoveAt(0);
		return values;
	}

}
