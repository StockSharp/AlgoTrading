# Buy Only EMA BB Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy only buys. Bands are centered on `EMA(close, EmaLength)` with distance `BandDeviation × population standard deviation(close, EmaLength)`, including the current candle. From flat, an unblocked close strictly above the EMA with nonzero deviation opens `Volume` long. The signal's lower band is frozen as the initial stop. The profit target is actual average entry plus `RewardRiskRatio × max(0, actual entry − initial stop)`.

Every later completed candle checks its low against the previous stop, then its high against the fixed target; the stop wins a simultaneous touch. A close strictly above the upper band activates an EMA trail, applied only after those exit checks. The stop can rise to the current EMA but never fall. A profit exit blocks new entries until a subsequent close strictly below the EMA; a stop exit does not create that block. Exits are full-position market orders after the candle, not intrabar protective orders.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `EmaLength` | `40` |
| `BandDeviation` | `0.7` |
| `RewardRiskRatio` | `3` |
| `CandleType` | `00:01:00` |
