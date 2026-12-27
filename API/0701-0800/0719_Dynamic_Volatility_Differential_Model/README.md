# Dynamic Volatility Differential Model — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Explicit implied-volatility percentages minus annualized realized log-return volatility form the differential. Entry requires the raw differential beyond ±7.1 standard deviations of its preceding five values. An opposite zero-line crossing closes the position.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
HV = 100*sqrt(AnnualizationPeriods)*SD(log(C/prior(C)),Length)
D = externalIVPercent-HV
bound = StdevMultiplier*SD(previous Length differentials)
long = flat && D>bound; short = flat && D<-bound
exitLong = crossDown(D,0); exitShort = crossUp(D,0)
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

External inputs must be supplied explicitly as distinct securities publishing the stated series in the stated units. Missing observations do not advance a joined signal. The BTC/TON mechanics fixtures do not provide real VIX, EPU, dominance or earnings history.

`AnnualizationPeriods=105120` corresponds to 365 continuous days of five-minute observations. Changing CandleType requires a matching annualization count. `VolatilitySymbol` is a descriptive provider label; `VolatilitySecurity` is the required mapped input. The mechanics fixture explicitly uses minute candles and AnnualizationPeriods=252 to test the calculation with BTC/TON proxy observations.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `5 min` |
| `Length` | `5` |
| `StdevMultiplier` | `7.1` |
| `VolatilitySecurity` | `null` |
| `VolatilitySymbol` | `TVC:VIX` |
| `AnnualizationPeriods` | `105120` |
