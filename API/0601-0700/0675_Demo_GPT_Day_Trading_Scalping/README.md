# Demo GPT Day Trading Scalping — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Two consecutive bullish candles + strict opening gap above the previous close + volume above the preceding 20-candle mean enter long. The mirrored bearish pattern closes the entire actual long. EMA, daily VWAP and prior-day Camarilla H3/L3 are reference outputs.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
volumeHigh = V > mean(V[-VolumeLookback:-1])
long = prior(C>O) && C>O && O>prior(C) && volumeHigh
exitLong = prior(C<O) && C<O && O<prior(C) && volumeHigh
VWAP(day) = sum(((H+L+C)/3)*V) / sum(V)
H3,L3 = priorDayClose +/- 1.1*(priorDayHigh-priorDayLow)/4
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation.  Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength` | `20` |
| `VolumeLookback` | `20` |

