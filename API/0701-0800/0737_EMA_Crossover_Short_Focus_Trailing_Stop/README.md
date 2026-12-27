# EMA Crossover Short Focus Trailing Stop — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

EMA13≥EMA33 selects long, otherwise short. Long exits on EMA13<EMA33; short exits on EMA13>EMA25. A trailing stop activates after TrailOffset price ticks of favorable movement and trails by TrailDistance ticks, with exit priority.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
long = EMA13>=EMA33; short = EMA13<EMA33
exitLong = EMA13<EMA33; exitShort = EMA13>EMA25
trailActive = favorable(bestClose-A)>=TrailOffset*PriceStep
trailExit = adverse(bestClose-C)>=TrailDistance*PriceStep
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `ShortEmaLength` | `13` |
| `MidEmaLength` | `25` |
| `LongEmaLength` | `33` |
| `TrailDistance` | `10` |
| `TrailOffset` | `2` |
