# Dual Phase Trend Regime — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Smoothed return volatility is periodically refitted against its CurrentPeriod mean to select high/low regimes. Fast and slow regression slopes supply oscillator crossings. SignalSource selects regime shifts, slope crossings or both; TradeDirection restricts entries.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
return = C/prior(C)-1
volatility = SMA(SD(return,VolatilityPeriod),Smoothing)
threshold = mean(last CurrentPeriod volatility), refit after RefitInterval intervening observations
highRegime = volatility>threshold
regimeSignal = regime changed ? sign(highRegime ? fastRegressionSlope : slowRegressionSlope) : 0
oscillatorSignal = cross(fastRegressionSlope-slowRegressionSlope,0)
SignalSource = Both | Regime | Oscillator
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `VolatilityPeriod` | `20` |
| `CurrentPeriod` | `50` |
| `RefitInterval` | `10` |
| `Smoothing` | `5` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `SignalSource` | `Both` |
| `TradeDirection` | `Both` |
