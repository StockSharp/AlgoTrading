# 3x Supertrend

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The **3x Supertrend** strategy uses three ATR-based bands with different periods and multipliers.
A long position is opened when price rises above all three bands and the fast band switches to
uptrend. The trade is closed when price falls below every band, signaling loss of bullish momentum.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := SuperTrend_1 changes bearish->bullish && C>ST_1 && C>ST_2 && C>ST_3
S := false
X_L := C<ST_1 && C<ST_2 && C<ST_3
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 30 min |
| AtrPeriod1 | 11 |
| Factor1 | 1 |
| AtrPeriod2 | 12 |
| Factor2 | 2 |
| AtrPeriod3 | 13 |
| Factor3 | 3 |
| CooldownBars | 10 |

## Source

- [C#](CS/TripleSupertrendStrategy.cs)
- [Python](PY/triple_supertrend_strategy.py)
