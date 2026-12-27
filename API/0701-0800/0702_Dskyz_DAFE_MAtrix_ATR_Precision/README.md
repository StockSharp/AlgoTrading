# Dskyz DAFE MAtrix ATR Precision — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Selectable EMA/SMA/WMA pairs trade their relative alignment through volume, ATR, UTC session and optional EMA trend filters. Fixed ATR stop, ATR target and ATR trailing distance have exit priority. TradeQuantity is the full target size.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
MA(type) = EMA | SMA | WMA
long/short = sign(fastMA-slowMA), with optional EMA trend filter
entryFilters = V>=MinimumVolume && ATR*AtrMultiplier>=VolatilityThreshold && UTC session
stop/target/trail distances = ATR*[FixedStopAtrMultiplier,ProfitTargetAtrMultiplier,TrailingStopAtrMultiplier]
targetQuantity = +/-TradeQuantity
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `FastMaType` | `EMA` |
| `FastMaLength` | `9` |
| `SlowMaType` | `SMA` |
| `SlowMaLength` | `30` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `1` |
| `UseTrendFilter` | `true` |
| `TrendMaLength` | `100` |
| `MinimumVolume` | `0` |
| `VolatilityThreshold` | `0` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `TrailingStopAtrMultiplier` | `2` |
| `ProfitTargetAtrMultiplier` | `3` |
| `FixedStopAtrMultiplier` | `2` |
| `TradeQuantity` | `1` |
