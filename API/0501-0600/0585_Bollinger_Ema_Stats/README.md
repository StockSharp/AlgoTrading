# Bollinger EMA Stats Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Two Bollinger sets use the same current-inclusive close SMA and population deviation over `BollingerLength`. From flat, buy below `mean − EntryMultiplier × sd` or sell above `mean + EntryMultiplier × sd`. The wider `StopMultiplier` must exceed the entry multiplier. Skip an entry whose close has already passed its wider stop band.

Freeze the appropriate outer stop price at the entry signal. For subsequent completed candles, a long closes fully if its low reaches that stop or its close reaches the current `EmaPeriod` EMA; a short uses the high and the opposite EMA inequality. The stop does not widen with later bands. Stop tests use the completed candle's extremes, with a market exit after that candle finishes; the EMA target follows completed closes.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `BollingerLength` | `20` |
| `EntryMultiplier` | `2` |
| `StopMultiplier` | `3` |
| `EmaPeriod` | `20` |
| `CandleType` | `00:01:00` |
