# DCA Strategy 2
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy buys when a green Heikin Ashi candle follows a red one within the specified year range. Positions are partially closed when RSI crosses below a threshold or the end date is reached.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

```text
HAclose = (Open+High+Low+Close)/4
first HAopen = (Open+Close)/2; next HAopen = (previousHAopen+previousHAclose)/2
after WilderRSI(Close,RsiLength) forms, red HA -> green HA adds Volume
StartYear <= current UTC decision year <= EndYear gates entries
held long and previousRSI >= ExitRsi and RSI < ExitRsi => reduce by ExitPercent
reduction = floor(actualPosition*ExitPercent/100/VolumeStep)*VolumeStep
at first decision year > EndYear reduce once by ExitPercent, then stop all activity
ExitPercent < 100 can intentionally leave a residual long after the end year
skip reductions below minimum volume; never short
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `StartYear` | `2021` |
| `EndYear` | `9999` |
| `ExitPercent` | `50` |
| `ExitRsi` | `70` |
| `RsiLength` | `14` |
