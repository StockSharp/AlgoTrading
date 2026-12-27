# Debug Console Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

A diagnostic console that retains bounded message history and writes strategy messages to the log.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Only new finished candles update results. Unfinished, duplicate and older inputs leave state unchanged. C# and Python implement the same calculations. The module registers no trading orders.

```text
WriteMessage(text) writes to the strategy log and appends to retained console history
retain only the latest MaxMessages messages; dropping old history does not suppress log output
Evaluate(finished candle) writes UTC timestamp, state and OHLC once
IsIntrabarEnabled=false: active candles are ignored
IsIntrabarEnabled=true: active candle updates are logged too
duplicate or older finished candles are ignored
MessageCount/GetMessage expose retained history; reset clears it; no orders
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaxMessages` | `100` |
| `IsIntrabarEnabled` | `false` |

