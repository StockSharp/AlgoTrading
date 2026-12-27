# Dynamic Breakout Master — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Prior Donchian breakouts and later retests need two selectable MAs, non-extreme RSI, above-average volume, ATR and UTC session confirmation. AccountSize × RiskPerTrade% divided by ATR stop distance sizes the position. ATR stop/trailing, reward target, RSI extremes or reversed MAs close it.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
breakout = C>max(previous highs) || C<min(previous lows)
retest = candle retests latest breakout boundary and closes beyond it
filters = MA direction && RsiOversold<RSI<RsiOverbought
    && ATR>AtrMultiplier && V>mean(previous volumes) && UTC session
quantity = floor(min(AccountSize*RiskPerTrade/100/(ATR*StopAtrMultiplier),MaxVolume)/VolumeStep)*VolumeStep
exit = ATR stop/trail || RewardRatio target || RSI extreme || adverse MA alignment
```

C# and Python use the rules below on finished candles. `C/O/H/L/V` denote close/open/high/low/total volume; `A` is the actual average entry fill price. Crossings require the previous accepted observation. Signal orders reach the full target from the actual position. Protection is checked at the finished close and submits a market order; it does not guarantee execution at the threshold. Exits take priority. Dates and session hours use UTC; sessions use candle OpenTime. Percentage parameters use percent units (`1 = 1%`).

`SMA`, `WMA` and `EMA` use completed observations; EMA is seeded with its initial SMA. `SD` is population standard deviation; regressions use observation indices. Higher frames are formed only from complete base-frame buckets, and the last completed higher-frame value remains available until the next complete bucket. Pivot signals become available only after all right-hand confirmation bars finish.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 min` |
| `DonchianLength` | `20` |
| `Ma1Length` | `20` |
| `Ma2Length` | `50` |
| `Ma1IsEma` | `true` |
| `Ma2IsEma` | `true` |
| `RsiPeriod` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `0` |
| `VolumeLength` | `20` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `RiskPerTrade` | `1` |
| `RewardRatio` | `2` |
| `AccountSize` | `100000` |
| `StopAtrMultiplier` | `2` |
| `TrailingStopAtrMultiplier` | `2` |
