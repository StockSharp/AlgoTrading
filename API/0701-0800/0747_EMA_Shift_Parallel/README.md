# EMA Shift Parallel — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Down-shifted/up-shifted fast EMA crossings select long/short independently. Side-specific fixed stops and activated trailing offsets use actual fills. Entry switches and optional adverse close signals operate independently; exits have priority.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
longLine = fastEMA*(1-LongShiftPercent/100)
shortLine = fastEMA*(1+ShortShiftPercent/100)
long = IsLongEnabled && crossUp(longLine,slowEMA)
short = IsShortEnabled && crossDown(shortLine,slowEMA)
stop = A*sideStopPercent/100
trailActive = favorable(bestClose-A)>=A*sideTrailingActivationPercent/100
trailDistance = A*sideTrailingOffsetPercent/100
exit = stop || activated trail || (IsCloseSignalEnabled && adverse side-line cross)
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |
| `FastEmaLength` | `10` |
| `SlowEmaLength` | `30` |
| `LongShiftPercent` | `0.1` |
| `ShortShiftPercent` | `0.1` |
| `LongStopPercent` | `2` |
| `ShortStopPercent` | `2` |
| `LongTrailingActivationPercent` | `1` |
| `ShortTrailingActivationPercent` | `1` |
| `LongTrailingOffsetPercent` | `0.5` |
| `ShortTrailingOffsetPercent` | `0.5` |
| `IsCloseSignalEnabled` | `true` |
