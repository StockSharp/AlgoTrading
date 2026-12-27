# Dual SuperTrend VIX Filter — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Two SuperTrends select direction. With the VIX filter enabled, longs need VIX above its mean; shorts need VIX above mean plus the standard-deviation buffer and above its TrendPeriod-old observation. Either SuperTrend flipping closes the held side.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
long = both SuperTrends up && (!UseVixFilter || VIX>mean(VIX,Lookback))
short = both SuperTrends down && (!UseVixFilter ||
    VIX>mean+StdDevMultiplier*SD && VIX>VIX[TrendPeriod])
exitLong = either SuperTrend down; exitShort = either SuperTrend up
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

External inputs must be supplied explicitly as distinct securities publishing the stated series in the stated units. Missing observations do not advance a joined signal. The BTC/TON mechanics fixtures do not provide real VIX, EPU, dominance or earnings history.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `SupertrendLength1` | `13` |
| `SupertrendMultiplier1` | `3.5` |
| `SupertrendLength2` | `8` |
| `SupertrendMultiplier2` | `5` |
| `UseVixFilter` | `true` |
| `VixSecurity` | `null` |
| `Lookback` | `252` |
| `TrendPeriod` | `10` |
| `StdDevMultiplier` | `1` |
| `EnableLong` | `true` |
| `EnableShort` | `true` |
