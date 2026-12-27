# Daily Performance Analysis Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Tracks performance by day of week and day of month while trading SuperTrend direction changes.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

```text
A = WilderATR(AtrLength); basicU/L = (High+Low)/2 +/- AtrMultiplier*A
U = basicU if basicU < previousU or previousClose > previousU, else previousU
L = basicL if basicL > previousL or previousClose < previousL, else previousL
initial formed direction = bullish; initial formation alone does not trade
bearish -> bullish when Close > U: target +Volume
bullish -> bearish when Close < L: target -Volume
TradingView direction -1 means bullish, +1 bearish (downward sign change buys)
realizedGross = closedQuantity*(actualExitFill-weightedActualEntryFill)*positionSign
group gross price profit by UTC closing-fill weekday and day of month
fees, financing and contract multiplier are excluded; reset clears report totals
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `AtrLength` | `10` |
| `AtrMultiplier` | `3` |
