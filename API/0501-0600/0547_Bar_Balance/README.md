# Bar Balance Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy measures the balance between upward and downward moves inside each candle. A positive balance suggests buyers dominate the bar, while a negative balance points to selling pressure.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
balance := H=L ? 0 : (C-O)/(H-L)
average := SMA(balance,BalanceLength)
L := balance>0 && average>0
S := balance<0 && average<0
opposite_signal => reverse_full_position
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CooldownBars | 350 |
| CandleType | 1 min |
| BalanceLength | 20 |

## Source

- [C#](CS/BarBalanceStrategy.cs)
- [Python](PY/bar_balance_strategy.py)
