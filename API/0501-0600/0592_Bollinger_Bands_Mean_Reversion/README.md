# Bollinger Bands Mean Reversion Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy buys mean-reversion dips and holds only long positions. Bollinger bands are the current-inclusive `SMA(close, BollingerLength) ± BollingerMultiplier × population standard deviation(close, BollingerLength)`. Once the window is formed, a close strictly below the lower band opens `Volume` from flat.

A close strictly above the upper band closes the full actually filled long position. Equality with either band creates no signal. There is no EMA crossover, short entry, middle-band exit or protective stop. All entries and exits are market orders after a completed candle.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
