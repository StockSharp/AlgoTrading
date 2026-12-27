# Adjustable MA & Alternating Extremities Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy uses Bollinger Bands to emulate the Adjustable Moving Average with alternating extremities. A long position is opened when price breaks above the upper band, while a short position is opened when price drops below the lower band. The overshoot state alternates, preventing consecutive trades in the same direction.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := cross_up(H,BB.upper) && last_signal!=L
S := !L && cross_down(L,BB.lower) && last_signal!=S
last_signal := alternating_signal_state
opposite_signal => reverse_full_position
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| Length | 50 |
| Multiplier | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Source

- [C#](CS/AdjustableMaAlternatingExtremitiesStrategy.cs)
- [Python](PY/adjustable_ma_alternating_extremities_strategy.py)
