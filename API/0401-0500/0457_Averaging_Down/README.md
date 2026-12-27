# Averaging Down Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy opens a position when price moves outside an ATR-based band around the EMA. If the market moves against the position, the strategy adds to it using step scaled percentage deviations (DCA). Profit is taken when price returns to the averaged entry plus a fixed percent.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := C > EMA(EmaLength) + ATR(AtrLength)*AtrMultiplier
S := C < EMA(EmaLength) - ATR(AtrLength)*AtrMultiplier
X_L := C >= E*(1+TpPercent/100)
X_S := C <= E*(1-TpPercent/100)
DCA_distance[k] := BaseDeviationPercent*StepScale^k/100
DCA_quantity[k] := floor_step(Volume*DcaSizeMultiplier^(k+1))
0 <= k < MaxDcaLevels; anchor := last_actual_fill
initial_quantity := Volume; cooldown_scope := new_cycles
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 30 min |
| EmaLength | 50 |
| AtrLength | 14 |
| AtrMultiplier | 2 |
| TpPercent | 2 |
| CooldownBars | 10 |
| BaseDeviationPercent | 1 |
| StepScale | 1.5 |
| DcaSizeMultiplier | 2 |
| MaxDcaLevels | 3 |

## Source

- [C#](CS/AveragingDownStrategy.cs)
- [Python](PY/averaging_down_strategy.py)
