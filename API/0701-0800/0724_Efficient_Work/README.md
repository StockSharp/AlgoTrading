# Efficient Work — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Compare the base SMA with SMAs of completed 5× and 10× frames. The base average above both opens/reverses long; below both opens/reverses short. Multiplying the base SMA length is not a substitute for higher-frame aggregation.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
fast = SMA(base closes,MaPeriod)
medium = SMA(completed MediumTfMultiplier*baseFrame closes,MaPeriod)
high = SMA(completed HighTfMultiplier*baseFrame closes,MaPeriod)
long = fast>medium && fast>high; short = fast<medium && fast<high
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `MaPeriod` | `20` |
| `MediumTfMultiplier` | `5` |
| `HighTfMultiplier` | `10` |
