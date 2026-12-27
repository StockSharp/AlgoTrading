# Cleaner Screeners Library

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The screener evaluates RSI separately for each selected security and publishes direction and strength ratings. It subscribes to one to seven instruments and creates no trading orders.

## Calculation and execution rules

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
RSI[security] = Wilder_RSI(own_finished_closes, RsiLength)
GetSignal = Buy if RSI >= WeakThreshold
    else Sell if RSI <= 100 - WeakThreshold else null
IsStrong = RSI >= StrongThreshold || RSI <= 100 - StrongThreshold
orders = none
```

Only new finished candles update results. Unfinished, duplicate and older inputs leave state unchanged. C# and Python implement the same calculations. The module registers no trading orders.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `RsiLength` | `14` |
| `StrongThreshold` | `70` |
| `WeakThreshold` | `60` |
| `Securities` | `[]` |
| `CandleType` | `00:01:00` |
