# Double AI Super Trend Trading — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Both SuperTrends must agree and both price WMAs must lie beyond their corresponding SuperTrend-line WMAs. The first SuperTrend's ATR trailing band closes a position when that trend flips, before a new opposite entry.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
ST_i = SuperTrend(ATR(AtrPeriod_i),Multiplier_i)
long = ST_1.up && ST_2.up && WMA(C,WmaLength1)>WMA(ST_1.line,WmaLength1)
    && WMA(C,WmaLength2)>WMA(ST_2.line,WmaLength2)
short = mirrored conditions
exitLong = !ST_1.up; exitShort = ST_1.up
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `Multiplier1` | `3` |
| `AtrPeriod2` | `20` |
| `Multiplier2` | `4` |
| `WmaLength1` | `10` |
| `WmaLength2` | `20` |
