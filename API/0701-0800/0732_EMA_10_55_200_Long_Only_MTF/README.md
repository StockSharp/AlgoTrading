# EMA 10 55 200 Long Only MTF — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The long-only base-frame EMA10/55/200/500 cross rules additionally need both completed daily and weekly EMA55>EMA200. EMA10 crossing below EMA200 or EMA500, or the 5% actual-entry stop, closes the position.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
long = flat && dailyEMA55>dailyEMA200 && weeklyEMA55>weeklyEMA200
    && ((crossUp(EMA10,EMA55) && H>EMA55) || crossUp(EMA55,EMA200) || crossUp(EMA10,EMA500))
exit = crossDown(EMA10,EMA200) || crossDown(EMA10,EMA500) || C<=A*(1-StopLossPercent/100)
higher frames: completed observations only
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

Published defaults are preserved. The packaged 2024 month cannot satisfy the 2025-only calendar or 12×30-day / 200-week warmups. Dedicated checks verify these limits and use explicitly declared shorter-frame or calendar-mapped mechanics profiles.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `4 h` |
| `EmaLength1` | `10` |
| `EmaLength2` | `55` |
| `EmaLength3` | `200` |
| `EmaLength4` | `500` |
| `DailyCandleType` | `1 d` |
| `WeeklyCandleType` | `7 d` |
| `StopLossPercent` | `5` |
