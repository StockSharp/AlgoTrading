# Bollinger and Stochastic Trailing Stop Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Entries combine current-inclusive Bollinger bands (`SMA(close) ± BollingerMultiplier × population standard deviation`) with stochastic %K. Raw %K is `100 × (close − lowest low) / (highest high − lowest low)` over `StochasticLength`; a flat range gives 50. The signal is its `StochasticSmoothing` SMA. From flat, close below the lower band and %K below `Oversold` opens a long; close above the upper band and %K above `Overbought` opens a short.

The first trailing stop is the actual average entry fill minus/plus `AtrMultiplier × WilderATR(AtrLength)` captured at entry. On each later finished candle, its close is checked against the previous stop first. If no exit occurs, the best close since entry and current ATR propose a new stop, which can only tighten. Exits close the full actual position at market after the candle finishes. There is no intrabar stop execution or direct reversal while a position is open.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `StochasticLength` | `14` |
| `StochasticSmoothing` | `3` |
| `Oversold` | `20` |
| `Overbought` | `80` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `CandleType` | `00:01:00` |
