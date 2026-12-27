# Daily Play Ace Spectrum
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategy that reproduces the TradingView "Day Play Ace Spectrum" study by drawing lines between past open prices. It contains no trading rules and is intended for visualization only.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Only new finished candles update results. Unfinished, duplicate and older inputs leave state unchanged. C# and Python implement the same calculations. The module registers no trading orders.

```text
retain the latest LookbackPeriod finished candle open times and opening prices
each new finished candle connects every retained previous open to its current open
left endpoint = (previous OpenTime, previous OpenPrice)
right endpoint = (current OpenTime, current OpenPrice)
LineCount, GetStartTime/Price and EndTime/Price expose the current bounded geometry
an attached StockSharp chart receives the line endpoints; no chart is required for calculation
active, duplicate and older candles leave geometry unchanged; no orders
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Days` |
| `LookbackPeriod` | `20` |

