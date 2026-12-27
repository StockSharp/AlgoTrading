# 80-20 Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy detects candles where price closes in the top or bottom 20% of the session. A bullish signal occurs when the close is within the upper fifth and the open is within the lower fifth of the range. A bearish signal occurs when the open is within the upper fifth and the close is within the lower fifth. The approach aims to capture rapid reversals from extreme candle closes.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := O<=L+(H-L)*RangePercent && C>=H-(H-L)*RangePercent
S := O>=H-(H-L)*RangePercent && C<=L+(H-L)*RangePercent
H=L => no_signal
opposite_signal => reverse_full_position
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 30 min |
| RangePercent | 0.2 |
| CooldownBars | 10 |

## Source

- [C#](CS/EightyTwentyStrategy.cs)
- [Python](PY/eighty_twenty_strategy.py)
