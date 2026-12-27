# Beta Weighted MA Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The Beta Weighted MA (BWMA) strategy uses a Beta distribution to weight recent prices, producing a moving average whose lag and smoothness can be tuned with alpha and beta parameters. The strategy enters a long position when price crosses above the BWMA and a short position when price crosses below it.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
x[j] := (j+0.5)/Length
w[j] := x[j]^(Alpha-1)*(1-x[j])^(Beta-1)
BetaMA := sum(C[t-j]*w[j])/sum(w)
Alpha>0; Beta>0
L := cross_up(C,BetaMA)
S := cross_down(C,BetaMA)
opposite_signal => reverse_full_position
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| Length | 50 |
| Alpha | 3 |
| Beta | 3 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Source

- [C#](CS/BetaWeightedMaStrategy.cs)
- [Python](PY/beta_weighted_ma_strategy.py)
