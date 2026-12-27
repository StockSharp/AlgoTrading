# Divergence for Many Indicators v4 — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Confirmed pivots count regular divergence votes from RSI, MACD histogram, Stochastic, CCI, Momentum, OBV and MFI. Two agreeing votes enter or reverse; fixed percentage protection can flatten first.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
oscillators = [RSI, MACDHistogram, Stochastic, CCI, C-C[MomentumPeriod], OBV, MFI]
OBV += sign(C-prior(C))*V
MFI = 100*sum(positiveTypicalMoney)/(sum(positiveTypicalMoney)+sum(negativeTypicalMoney))
entry = count(agreeing regular divergence votes)>=MinDivergence
exit = adverse StopLossPercent || favorable TakeProfitPercent || opposite divergence
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `5 min` |
| `PivotLeft` | `5` |
| `PivotRight` | `5` |
| `MinDivergence` | `2` |
| `RsiPeriod` | `14` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `StochasticPeriod` | `14` |
| `CciPeriod` | `20` |
| `MomentumPeriod` | `10` |
| `MfiPeriod` | `14` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
