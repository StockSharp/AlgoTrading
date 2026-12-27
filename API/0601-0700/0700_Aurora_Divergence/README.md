# Aurora Divergence — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Opposite linear-regression slopes of price and OBV identify divergence. Completed higher-frame MA, optional price z-score and minimum ATR filter entries. ATR protection, maximum holding bars and post-exit cooldown govern exits and subsequent entries.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
OBV += sign(C-prior(C))*V
long = slope(C,Lookback)<0 && slope(OBV,Lookback)>0
    && (!IsHtfFilterEnabled || C>completedHTFSMA)
    && (!UseZFilter || z(C,ZLength)<=-ZThreshold) && ATR>AtrThreshold
short = mirrored conditions
exit = ATR stop/target || barsHeld>=MaxBarsInTrade
nextEntry = postExitAcceptedBars>=CooldownBars
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `Lookback` | `20` |
| `ZLength` | `20` |
| `ZThreshold` | `1` |
| `UseZFilter` | `false` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `AtrLength` | `14` |
| `AtrThreshold` | `0` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
| `MaxBarsInTrade` | `50` |
| `CooldownBars` | `5` |
| `IsHtfFilterEnabled` | `true` |

