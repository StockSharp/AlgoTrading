# Bitcoin Momentum
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Long-only momentum strategy using a completed higher-timeframe EMA. Higher intervals must be integer multiples of the base interval. UTC buckets contribute only with all base bars and the closing boundary present; seven-day buckets start on Monday. Default formation needs 20 complete weeks, so a one-month archive cannot exercise default entries.

Entry requires a formed EMA, ATR and high window, a finished base close above the higher EMA, and an opening time within the inclusive UTC date range. The caution condition is defined as a bearish base candle **and** ATR increasing from its previous formed value. Caution prevents entry. From flat, the target is `+Volume`.

The initial trail is `highest(high, TrailStopLookback) − ATR × TrailStopMultiplier`. A held position first checks the previous candle's trail; only afterward can the level rise with `max(previousTrail, newLevel)`. It never loosens. Close the entire actual position on a finished close at or below that trail, below the completed higher EMA, or after `EndTime`. These are close-based exits, not intrabar native stops.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1.00:00:00` |
| `HigherCandleType` | `7.00:00:00` |
| `EmaLength` | `20` |
| `AtrLength` | `5` |
| `TrailStopLookback` | `7` |
| `TrailStopMultiplier` | `0.2` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `EndTime` | `2099-01-01T00:00:00Z` |
