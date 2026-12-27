# Bollinger Bands + RSI Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This long-only strategy combines current-inclusive Bollinger bands (`SMA(close, BollingerLength) ± BollingerMultiplier × population standard deviation`) with Wilder RSI of `RsiLength`. From flat, a close strictly below the lower band and RSI strictly below `Oversold` opens `Volume` long.

The full position exits when RSI crosses upward through `RsiExitLevel` (previous value at or below, current strictly above), or when close is strictly above the upper band and RSI strictly above `Overbought`. There is no short entry and no protective stop. The previously unspecified RSI thresholds are explicitly set to 30/70 with exit level 50; all are configurable. Signals create market orders after a finished candle.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `Oversold` | `30` |
| `Overbought` | `70` |
| `RsiExitLevel` | `50` |
| `CandleType` | `00:01:00` |
