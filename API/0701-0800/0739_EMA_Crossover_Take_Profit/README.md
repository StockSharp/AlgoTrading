# EMA Crossover Take Profit — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

EMA20/50 crossings select direction; EMA200 is a reference output. Four frozen target prices use the signal candle's high-low range relative to actual entry fills. Reaching any target or a 3% stop closes the full position. CandleDirection exposes bullish/bearish colouring.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
entry = EMA20/EMA50 crossover; reference = EMA(C,ReferenceEmaLength)
range = signalHigh-signalLow; target_i = A+sign(position)*range*TargetMultiplier_i
exit = any target reached || adverse A*StopLossPercent/100
CandleDirection = sign(EMA20-EMA50)
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

When a chart is attached, finished candles are explicitly coloured green for fast EMA ≥ slow EMA and red otherwise.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `20` |
| `SlowEmaLength` | `50` |
| `ReferenceEmaLength` | `200` |
| `TargetMultiplier1` | `1` |
| `TargetMultiplier2` | `2` |
| `TargetMultiplier3` | `3` |
| `TargetMultiplier4` | `4` |
| `StopLossPercent` | `3` |

