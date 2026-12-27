# Bitcoin CME–Spot Spread
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades the futures leg of the CME Bitcoin / Bitfinex BTCUSD spread. Set `Security` to the futures contract and `SpotSecurity` to a distinct spot instrument in the same quote currency. Both feeds must supply the same finished candle interval. Only equal UTC opening times form a pair; missing legs never reuse an old price.

The spread is `F − S`. Bollinger bands use the mean and population standard deviation of the **preceding** `Length` paired closes, excluding the current pair. A flat strategy buys `Volume` below the lower band or sells `Volume` above the upper band. No entry is allowed before the window is formed or when its deviation is zero.

Four cumulative profit levels are `1, 2, 3, 4 × TakeProfitStepPercent` percent from the weighted actual futures entry price. They close quarters of the initially filled quantity. Remaining quantities are rounded down to the instrument's volume step, so small positions can combine several levels. `MaxHoldBars` counts matched pairs after the first entry fill and closes the whole remaining position independently of a new band signal. Profit and time decisions use finished closes; the spot leg is observed and is not traded.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `BandMultiplier` | `2` |
| `MaxHoldBars` | `100` |
| `TakeProfitStepPercent` | `1` |
| `CandleType` | `00:01:00` |

