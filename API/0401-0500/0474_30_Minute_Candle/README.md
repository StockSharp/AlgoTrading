# 30-Minute Candle Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This approach compares the current 30-minute candle opening price with the previous candle's close.
If a new candle opens above the prior close, a long position is opened.
When already long and the next candle gaps down below the previous close, the strategy reverses to a short position.
All open positions are closed one minute before the current candle finishes.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
decision := first_available_minute(new_window)
L := O>previous_complete_window.C && position<=0
S := O<previous_complete_window.C && position>0
required_inputs := {CandleType, 1_minute}
deadline := window.end-CloseBefore
current_market_time>=deadline => target=0
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

The published short rule requires an existing long. After timely pre-close liquidation, a flat account does not open a new short on the next downward gap.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 30 min |
| CloseBefore | 1 min |

## Source

- [C#](CS/ThirtyMinuteCandleStrategy.cs)
- [Python](PY/thirty_minute_candle_strategy.py)
