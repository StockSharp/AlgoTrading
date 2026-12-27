namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;
using Ecng.Logging;

using StockSharp.Algo;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Debug Console Strategy with finalized data and explicit inputs.</summary>
public class DebugConsoleStrategy : Strategy
{
	private readonly StrategyParam<DataType> _candleType;
	private readonly StrategyParam<int> _maxMessages;
	private readonly StrategyParam<bool> _isIntrabarEnabled;
	private readonly List<string> _messages = [];
	private DateTime _lastFinished;

	/// <summary>Initializes the strategy parameters.</summary>
	public DebugConsoleStrategy()
	{
		_candleType = Param<DataType>(nameof(CandleType), TimeSpan.FromMinutes(1).TimeFrame()).SetDisplay(nameof(CandleType), "Finished source candle interval.", "Parameters");
		_maxMessages = Param<int>(nameof(MaxMessages), 100).SetDisplay(nameof(MaxMessages), "MaxMessages calculation length.", "Parameters");
		_isIntrabarEnabled = Param<bool>(nameof(IsIntrabarEnabled), false).SetDisplay(nameof(IsIntrabarEnabled), "IsIntrabarEnabled switch.", "Parameters");

	}

	/// <summary>Finished source candle interval.</summary>
	public DataType CandleType
	{
		get => _candleType.Value;
		set => _candleType.Value = value;
	}

	/// <summary>MaxMessages calculation length.</summary>
	public int MaxMessages
	{
		get => _maxMessages.Value;
		set => _maxMessages.Value = value;
	}

	/// <summary>IsIntrabarEnabled switch.</summary>
	public bool IsIntrabarEnabled
	{
		get => _isIntrabarEnabled.Value;
		set => _isIntrabarEnabled.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [(Security, CandleType)];

	/// <inheritdoc />
	protected override void OnReseted()
	{
		base.OnReseted();
		_messages.Clear(); _lastFinished = default;
	}

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		ValidateParameters();
		base.OnStarted2(time);
		SubscribeCandles(CandleType).Bind(c => Evaluate(c)).Start();
	}

	/// <summary>Retained console history length.</summary>
	public int MessageCount => _messages.Count;

	/// <summary>Gets a retained console message in chronological order.</summary>
	public string GetMessage(int index) => _messages[index];

	/// <summary>Appends a message to bounded history and writes it to the strategy log.</summary>
	public void WriteMessage(string message)
	{
		ArgumentNullException.ThrowIfNull(message); ValidateParameters(); _messages.Add(message);
		while (_messages.Count > MaxMessages) _messages.RemoveAt(0);
		this.AddInfoLog("{0}", message);
	}

	/// <summary>Logs finished candles once; active candle messages require explicit opt-in.</summary>
	public bool Evaluate(ICandleMessage candle)
	{
		ValidateParameters();
		if (candle.OpenTime <= _lastFinished || candle.State != CandleStates.Finished && !IsIntrabarEnabled) return false;
		if (candle.State == CandleStates.Finished) _lastFinished = candle.OpenTime;
		WriteMessage(FormattableString.Invariant($"{candle.OpenTime:O} {candle.State} O={candle.OpenPrice} H={candle.HighPrice} L={candle.LowPrice} C={candle.ClosePrice}"));
		return true;
	}

	private void ValidateParameters()
	{
		if (CandleType.Arg is not TimeSpan frame || frame <= TimeSpan.Zero || MaxMessages < 1) throw new InvalidOperationException("A positive candle interval and console capacity are required.");
	}
}
