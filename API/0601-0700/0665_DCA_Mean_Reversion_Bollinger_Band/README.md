# DCA Mean Reversion Bollinger Band Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Buys a fixed dollar amount when price crosses below the lower Bollinger Band or on the first day of each month. All positions are closed on a specified date.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

Quote budgets assume an instrument quoted in the budget currency. Quantity is rounded down to the security volume step and checked against its limits. Market fills can change the actual notional. A short archive or an unreachable profit threshold does not establish default exit behavior.

```text
M = SMA(Close,BollingerPeriod); L = M-BollingerMultiplier*populationSD(Close)
dates: OpenDate.Date <= candle.OpenTime.Date < CloseDate.Date
Bollinger signal: previousClose >= previousL and Close < L
monthly signal: first eligible formed finished candle in each new UTC calendar month
StrategyMode=Bollinger/Monthly/Combined selects the signals; simultaneous signals make one order
each signal buys floor(min(InvestmentAmount/Close,MaxVolume)/VolumeStep)*VolumeStep
quantities below MinVolume are skipped; all purchases add to the actual long
at/after CloseDate, sell the full remaining long once
decimal arithmetic preserves exact volume-step multiples in both languages
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `5 Minutes` |
| `InvestmentAmount` | `200` |
| `OpenDate` | `DateTime.MinValue` |
| `CloseDate` | `DateTime.MaxValue` |
| `StrategyMode` | `"Combined"` |
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
