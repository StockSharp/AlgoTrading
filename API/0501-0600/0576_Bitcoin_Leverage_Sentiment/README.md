# Bitcoin Leverage Sentiment
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades crossings of the Z-score of published Bitcoin long/short position ratios. Configure `RatioHistoryFile` with an actual UTF-8 CSV headed `Time,LongShortRatio`. Times must be strictly increasing UTC publication times; ratios must be positive invariant-culture decimals. The empty default path must be configured before startup. Price candles do not substitute for sentiment data.

At each finished price candle, consume only observations published by its close. Future rows remain unavailable and consumed rows cannot retrigger signals. The `ZLength`-observation mean and population deviation include the current publication. No signal occurs before formation or with zero deviation.

An upward crossing of `LongEntry` targets `+Volume`; a downward crossing of `ShortEntry` targets `−Volume`. Longs close on a downward crossing of `LongExit`, shorts on an upward crossing of `ShortExit`. `TradeDirection = null` allows both, `Buy` only long entries, and `Sell` only short entries. A prohibited opposite entry can close the existing position but cannot open prohibited exposure. Orders use the full difference from the actual filled position. There are no protective stops.

If several ratios become available within one price candle, include them all in the window and compare the final Z-score with the preceding price candle's score. Intermediate publications cannot erase a crossing that remains valid at the close.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `RatioHistoryFile` | `""` |
| `ZLength` | `252` |
| `LongEntry` | `1` |
| `LongExit` | `-1.618` |
| `ShortEntry` | `-1.618` |
| `ShortExit` | `1` |
| `TradeDirection` | `null` |
| `CandleType` | `1.00:00:00` |
