# Arpeet MACD Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The Arpeet MACD strategy trades MACD crossovers with a zero-line filter. A long signal appears when the MACD line crosses above the signal line while remaining below zero. A short signal occurs when the MACD crosses below the signal line above zero.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
MACD := EMA(FastLength)-EMA(SlowLength)
signal := EMA(MACD,SignalLength)
L := cross_up(MACD,signal) && MACD<0
S := cross_down(MACD,signal) && MACD>0
opposite_signal => reverse_full_position_or_flat_during_cooldown
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 1 min |
| FastLength | 12 |
| SlowLength | 26 |
| SignalLength | 9 |
| CooldownBars | 350 |

## Source

- [C#](CS/ArpeetMacdStrategy.cs)
- [Python](PY/arpeet_macd_strategy.py)
