# Bitcoin Futures–Spot Tri-Frame
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades the futures leg using the raw spread `F − S` against a distinct `SpotSecurity` in the same quote currency. Set `Security` to the futures contract and supply both finished candle feeds. Exact UTC opening times must match; a missing leg is never forward-filled.

Each of three timeframes has its own `Length`-sample mean and population standard deviation, including its latest completed spread. The second and third intervals must be increasing integer multiples of the source interval. A higher bucket is committed only when all its source pairs and its final boundary are present. Its last completed Z-score is retained between closes; incomplete buckets cannot signal.

All three scores strictly above `ZThreshold` target `+Volume`; all three below `−ZThreshold` target `−Volume`. Otherwise no new direction is selected. A reversal trades the full difference from the actual filled position. `HoldDays` closes the remaining position after calendar days from its first entry fill. Optional native `TakeProfitPercent` and `StopLossPercent` use actual futures fills; zero disables either protection.

The holding deadline is checked on finished futures candles even if spot quotes stop. The exit candle cannot reopen the position; native protective exits use market orders.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `ZThreshold` | `1` |
| `SecondTimeFrame` | `00:05:00` |
| `ThirdTimeFrame` | `00:15:00` |
| `HoldDays` | `5` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |
| `CandleType` | `00:01:00` |
