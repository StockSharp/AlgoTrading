# Donchian WMA Crossover — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Long only during TradingYear=2025: Donchian lower bound crosses above WMA. Exit on the 0.01% actual-entry profit, a downward cross with falling WMA, or the first observation outside that year.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
D = min(L,DonchianLength); W = WMA(C,WmaLength)
long = year(OpenTime)==TradingYear && crossUp(D,W)
exit = C>=A*(1+TakeProfitPercent/100)
    || (crossDown(D,W) && W<prior(W)) || year(OpenTime)!=TradingYear
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

Published defaults are preserved. The packaged 2024 month cannot satisfy the 2025-only calendar or 12×30-day / 200-week warmups. Dedicated checks verify these limits and use explicitly declared shorter-frame or calendar-mapped mechanics profiles.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `5 min` |
| `DonchianLength` | `7` |
| `WmaLength` | `62` |
| `TakeProfitPercent` | `0.01` |
| `TradingYear` | `2025` |
