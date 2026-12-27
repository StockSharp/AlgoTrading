# Bollinger Bands Enhanced Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This long-only strategy buys a dip only when the entire signal candle stays above `EMA(EmaPeriod)`: its low must be strictly above EMA and at or below the lower Bollinger band. Bands use `SMA(close, BollingerPeriod) ± BollingerMultiplier × population standard deviation`, including the current candle.

Wilder `ATR(AtrPeriod)` is frozen at the entry signal. From actual average entry, the stop is `StopAtr × ATR` below and the activation level `TrailAtr × ATR` above. A later finished candle whose low touches the stop closes the full position. After a candle's high reaches the activation level, subsequent candles can also exit when close is strictly below the current middle SMA. Activation takes effect on the next candle, never retroactively on the candle that first reached it. The stop has priority. Both exits are market orders after candle completion; the activation level is not a profit order or an ATR trailing stop.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
| `EmaPeriod` | `200` |
| `AtrPeriod` | `14` |
| `StopAtr` | `1.75` |
| `TrailAtr` | `2.25` |
| `CandleType` | `00:01:00` |

