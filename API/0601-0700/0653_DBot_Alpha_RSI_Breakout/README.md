# Alpha RSI Breakout Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Uses SMA and RSI to capture RSI crossovers above a threshold when price is above the SMA. Trailing stop activates after RSI reaches a take-profit level. Exits on RSI stop loss, reaching take profit, or trailing stop.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

RSI uses Wilder smoothing. Manual trailing exits use completed closes and submit a market order after the candle finishes. Their timing and fill price differ from an intrabar stop.

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close > S => target +Volume
highClose = max(actualEntryFill, subsequent finished closes)
R < StopRsi => target 0
R >= TakeProfitRsi: if trailing disabled, target 0; otherwise arm the trailing exit
armed trailing and Close <= highClose*(1-TrailPercent/100) => target 0
manual exits are evaluated after finished candles; no intrabar stop execution is claimed
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `40` |
| `TakeProfitRsi` | `75` |
| `TrailPercent` | `1` |
| `IsTrailingEnabled` | `true` |
