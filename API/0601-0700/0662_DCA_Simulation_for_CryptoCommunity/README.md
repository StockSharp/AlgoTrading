# DCA Simulation for CryptoCommunity Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy simulates dollar cost averaging with optional safety orders and a trailing take-profit. It starts with a base order and can periodically invest additional capital or average down after price drops.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

Quote budgets assume an instrument quoted in the budget currency. Quantity is rounded down to the security volume step and checked against its limits. Market fills can change the actual notional. A short archive or an unreachable profit threshold does not establish default exit behavior.

```text
eligible dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
flat and eligible => buy BaseAmount in quote currency
average entry uses actual fills, not signal closes
held long: safetyPeak = max(safetyPeak,Close)
if IsSafetyEnabled and Close <= safetyPeak*(1-SafetyDeviationPercent/100):
    buy SafetyAmount; reset safetyPeak to this Close
else if IsDcaEnabled and elapsed finished bars since base entry % DcaEveryCandles == 0:
    buy DcaAmount
Close >= averageFilledEntry*(1+TakeProfitPercent/100) arms profit exit
armed and trailing disabled => full market close
armed and trailing enabled => track qualifying peak; Close <= peak*(1-TrailPercent/100) closes
profit exit has priority over additions; safety has priority over a simultaneous periodic buy
at/after EndDate, liquidate the actual long and stop buying
quantity = floored quote budget / signal Close within instrument bounds
exits use finished closes, not intrabar high/low; a market fill may differ
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `BaseAmount` | `100` |
| `DcaAmount` | `10` |
| `DcaEveryCandles` | `30` |
| `IsDcaEnabled` | `true` |
| `SafetyAmount` | `100` |
| `SafetyDeviationPercent` | `15` |
| `IsSafetyEnabled` | `true` |
| `TakeProfitPercent` | `1000` |
| `TrailPercent` | `25` |
| `IsTrailingEnabled` | `true` |
| `StartDate` | `2021-11-01T00:00:00Z` |
| `EndDate` | `9999-01-01T00:00:00Z` |
