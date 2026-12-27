# Divergence For Many Indicators — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Confirmed price pivots compare RSI and MACD histogram with their values at the preceding same-side pivot. At least MinDivergence regular bullish/bearish divergences reverse to the full long/short target.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
M = EMA(C,MacdFastPeriod)-EMA(C,MacdSlowPeriod)
histogram = M-EMA(M,MacdSignalPeriod)
oscillators = [RSI(C,RsiPeriod),histogram]
bull = priceLow<priorPivotLow && oscillator>priorPivotOscillator
bear = priceHigh>priorPivotHigh && oscillator<priorPivotOscillator
entry = count(agreeing regular divergence votes)>=MinDivergence
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `RsiPeriod` | `14` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `MinDivergence` | `2` |
| `PivotLeft` | `3` |
| `PivotRight` | `3` |
