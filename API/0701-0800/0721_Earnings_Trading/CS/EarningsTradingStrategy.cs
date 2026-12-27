namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Earnings Trading trading rules.</summary>
public class EarningsTradingStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<DateTime> _entryDate1;
	private readonly StrategyParam<DateTime> _exitDate1;
	private readonly StrategyParam<DateTime> _entryDate2;
	private readonly StrategyParam<DateTime> _exitDate2;
	private readonly StrategyParam<string> _direction;
	private DateTime _lastTime;
	private Order _pending;
	private readonly bool[] _entered = new bool[2];
	private int _activeSlot = -1;

	/// <summary>Initializes the strategy parameters.</summary>
	public EarningsTradingStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromDays(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_entryDate1 = Param<DateTime>(nameof(EntryDate1), DateTime.MaxValue).SetDisplay(nameof(EntryDate1), "First explicitly configured UTC entry date; MaxValue disables the slot.", "Parameters");
		_exitDate1 = Param<DateTime>(nameof(ExitDate1), DateTime.MaxValue).SetDisplay(nameof(ExitDate1), "First explicitly configured UTC exit date.", "Parameters");
		_entryDate2 = Param<DateTime>(nameof(EntryDate2), DateTime.MaxValue).SetDisplay(nameof(EntryDate2), "Second explicitly configured UTC entry date.", "Parameters");
		_exitDate2 = Param<DateTime>(nameof(ExitDate2), DateTime.MaxValue).SetDisplay(nameof(ExitDate2), "Second explicitly configured UTC exit date.", "Parameters");
		_direction = Param<string>(nameof(Direction), "Long").SetDisplay(nameof(Direction), "Direction selection.", "Parameters");
		OrderRegistering += order => _pending = order;
		OwnTradeReceived += (_, _) => { if (Position != 0m && _activeSlot >= 0) _entered[_activeSlot] = true; };

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>First explicitly configured UTC entry date; MaxValue disables the slot.</summary>
	public DateTime EntryDate1
	{
		get => _entryDate1.Value;
		set => _entryDate1.Value = value;
	}

	/// <summary>First explicitly configured UTC exit date.</summary>
	public DateTime ExitDate1
	{
		get => _exitDate1.Value;
		set => _exitDate1.Value = value;
	}

	/// <summary>Second explicitly configured UTC entry date.</summary>
	public DateTime EntryDate2
	{
		get => _entryDate2.Value;
		set => _entryDate2.Value = value;
	}

	/// <summary>Second explicitly configured UTC exit date.</summary>
	public DateTime ExitDate2
	{
		get => _exitDate2.Value;
		set => _exitDate2.Value = value;
	}

	/// <summary>Direction selection.</summary>
	public string Direction
	{
		get => _direction.Value;
		set => _direction.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities()
	{
		ValidateSchedule(); return [(Security, CandleType)];
	}

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_lastTime = default;
		_pending = null;
		Array.Clear(_entered); _activeSlot = -1;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		ValidateSchedule();
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || Direction is not ("Long" or "Short") || EntryDate1 != DateTime.MaxValue && ExitDate1 <= EntryDate1 || EntryDate2 != DateTime.MaxValue && ExitDate2 <= EntryDate2)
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
		if (!CanTrade()) return;
		var date = candle.OpenTime.Date; var entries = new[] { EntryDate1.Date, EntryDate2.Date }; var exits = new[] { ExitDate1.Date, ExitDate2.Date };
		if (Position != 0m && _activeSlot >= 0 && date >= exits[_activeSlot]) { MoveTo(0m); return; }
		if (Position != 0m) return;
		for (var i = 0; i < 2; i++)
		{
			if (_entered[i] || date < entries[i] || date >= exits[i]) continue;
			_activeSlot = i; MoveTo(Direction == "Long" ? Volume : -Volume); break;
		}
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

	private void ValidateSchedule()
	{
		if (EntryDate1 == DateTime.MaxValue && EntryDate2 == DateTime.MaxValue) throw new InvalidOperationException("At least one explicit UTC earnings schedule is required.");
		foreach (var (entry, exit) in new[] { (EntryDate1, ExitDate1), (EntryDate2, ExitDate2) })
			if (entry != DateTime.MaxValue && (entry.Kind != DateTimeKind.Utc || exit.Kind != DateTimeKind.Utc || exit.Date <= entry.Date)) throw new InvalidOperationException("Configured earnings dates must be UTC and exit after entry.");
	}
}
