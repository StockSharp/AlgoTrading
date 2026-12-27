# Dynamic Dots Dashboard — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The causally displaced Ichimoku cloud and two true zero-lag EMAs each cast a signed price-position vote. The majority sets the full long/short target; DashboardScore exposes the current signed total.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
mid(n) = (max(H,n)+min(L,n))/2
spanA = (mid(TenkanLength)+mid(KijunLength))/2
spanB = mid(SenkouLength); cloud uses spans from Displacement bars earlier
ZLEMA(n) = EMA(2*C-C[floor((n-1)/2)],n)
DashboardScore = cloudVote + sign(C-fastZLEMA) + sign(C-slowZLEMA)
direction = sign(DashboardScore); zero score holds position
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

The signed dashboard vote is also submitted to a separate chart area when a chart is attached.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `TenkanLength` | `9` |
| `KijunLength` | `26` |
| `SenkouLength` | `52` |
| `Displacement` | `26` |
| `ZeroLagFastLength` | `10` |
| `ZeroLagSlowLength` | `30` |
