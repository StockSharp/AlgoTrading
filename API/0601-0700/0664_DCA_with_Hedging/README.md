# DCA Strategy with Hedging
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy enters long after three consecutive candles close above the EMA and enters short after three consecutive candles close below it. Additional positions are added when price moves against the latest entry by a given percentage. The whole position is closed once price moves by the take profit percentage from the average entry price.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

```text
E = EMA(Close,EmaLength); count consecutive finished closes strictly above/below E
flat and at least 3 above => buy InitialPositionSize
flat and at least 3 below => sell InitialPositionSize
held long and Close <= latestActualEntryFill*(1-DcaIntervalPercent/100) => add InitialPositionSize
held short and Close >= latestActualEntryFill*(1+DcaIntervalPercent/100) => add a short InitialPositionSize
long Close >= weightedActualEntry*(1+TakeProfitPercent/100) => full close
short Close <= weightedActualEntry*(1-TakeProfitPercent/100) => full close
profit exit has priority over additions
this strategy uses one net position, in either direction; it does not open simultaneous independent hedged books
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `EmaLength` | `50` |
| `DcaIntervalPercent` | `2` |
| `TakeProfitPercent` | `2` |
| `InitialPositionSize` | `1` |

