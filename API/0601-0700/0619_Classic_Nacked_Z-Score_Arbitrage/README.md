# Classic Nacked Z-Score Arbitrage Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy trades the spread between two assets using the Z-Score. When the spread's z-score rises above a positive threshold the strategy sells the first asset and buys the second. When the z-score drops below the negative threshold it buys the first asset and sells the second. Positions are closed when the z-score reverts toward zero.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
require SecondSecurity != null && SecondSecurity.Id != Security.Id
sample = primary_close - secondary_close
accept_only_finished_samples_with_identical_UTC_open_times
z = (sample - SMA(sample, LookbackPeriod)) / population_STD(sample, LookbackPeriod)
population_STD == 0 -> z = 0
flat && z > ZScoreThreshold -> targets = (-Volume, +Volume)
flat && z < -ZScoreThreshold -> targets = (+Volume, -Volume)
long_primary && z >= 0 -> targets = (0, 0)
short_primary && z <= 0 -> targets = (0, 0)
each_leg_order = target[leg] - actual_own_filled_position[leg]
wait_until_both_previous_orders_finish
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `LookbackPeriod` | `20` |
| `ZScoreThreshold` | `2` |
| `SecondSecurity` | `null` |
| `CandleType` | `00:01:00` |
