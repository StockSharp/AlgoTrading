# BullBear Volume Percentile TP
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Bull/Bear power is `high + low − 2 × EMA(close)`. Its Z-score uses a current-inclusive `ZLength` mean and population standard deviation after the EMA is formed. A strict upward crossing of `ZThreshold` targets `+Volume`; a downward crossing of `−ZThreshold` targets `−Volume`. An opposite entry reverses the entire filled position. A long closes on a downward zero crossing and a short on an upward zero crossing.

Price and volume percentiles are inclusive ranks `count(value ≤ current) / PercentileLength`, including the current candle. At entry, freeze `factor = volume / SMA(volume) × (0.5 + volumeRank) × (0.5 + priceFactor)`, where `priceFactor = 1 − priceRank` for longs and `priceRank` for shorts. Freeze three distances `ATR × factor × Target1/2/3`; targets use the weighted actual entry price.

Reached targets close cumulative thirds of the initially filled quantity; the third closes all. Remaining quantities are rounded down to the volume step. All windows must form before an entry. No new entry is allowed with zero power deviation or unusable volume. Existing profit exits remain active without a new crossing. Signal and profit decisions use finished closes; there is no separate stop-loss.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `EmaLength` | `21` |
| `ZLength` | `252` |
| `ZThreshold` | `1.618` |
| `AtrLength` | `20` |
| `VolumeLength` | `100` |
| `PercentileLength` | `100` |
| `Target1` | `1.618` |
| `Target2` | `2.382` |
| `Target3` | `3.618` |
| `CandleType` | `00:01:00` |
