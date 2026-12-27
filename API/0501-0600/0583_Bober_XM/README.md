# Bober XM Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Keltner center is `EMA(close, EmaPeriod)` and its bounds are `center ± KeltnerMultiplier × WilderATR(AtrPeriod)`. All component windows must form, including the two-stage Wilder ADX. With ADX strictly above `AdxThreshold`, a close above both the upper channel and `WMA(WmaPeriod)` targets `+Volume`; a close below the lower channel and WMA targets `−Volume`.

OBV adds volume on a rising close, subtracts it on a falling close and keeps it on an unchanged close. Its `ObvMaPeriod` SMA includes the current value. While ADX remains above the threshold, a long closes fully when OBV is below that mean, and a short when OBV is above it. These exits take priority over a new direction. Native `StopLossPercent` protection uses actual entry fills and market exits; zero disables the stop.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `10` |
| `KeltnerMultiplier` | `1.5` |
| `WmaPeriod` | `15` |
| `ObvMaPeriod` | `22` |
| `AdxPeriod` | `60` |
| `AdxThreshold` | `35` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:05:00` |

