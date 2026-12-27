# Double Vegas SuperTrend Enhanced — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Two SuperTrends adapt their multipliers to each Vegas window's relative price volatility. Agreement selects direction; TradeDirection restricts entries. Optional hold days and selectable percentage stop/profit exits operate from actual fills.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
adapt_i = Multiplier_i*(1+VolatilityAdjustment_i*SD(C,VegasWindow_i)/mean(C,VegasWindow_i))
ST_i = SuperTrend(ATR(AtrPeriod_i),adapt_i)
long/short = both ST directions agree && TradeDirection allows entry
TPSLCondition = Both | Stop | Profit | None
holdExit = UseHoldDays && CurrentTime-firstActualFillTime>=HoldDays*24h
firstActualFillTime resets when a filled order changes the position side
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `VegasWindow1` | `20` |
| `Multiplier1` | `3` |
| `VolatilityAdjustment1` | `1` |
| `AtrPeriod2` | `20` |
| `VegasWindow2` | `40` |
| `Multiplier2` | `4` |
| `VolatilityAdjustment2` | `1` |
| `TradeDirection` | `Both` |
| `UseHoldDays` | `false` |
| `HoldDays` | `5` |
| `TPSLCondition` | `Both` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
