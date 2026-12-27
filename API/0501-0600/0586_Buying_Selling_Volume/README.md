# Buying Selling Volume Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Buying and selling volume are OHLC estimates: `buy = volume × (close − low) / (high − low)` and `sell = volume − buy`; a flat candle splits volume equally. Pressure is `abs(buy − sell)`. Its current-inclusive `Length` SMA plus `StdDev` population deviations is the upper threshold. Weekly VWAP uses `(high + low + close) / 3`, weighted by volume and reset each Monday at 00:00 UTC. Pressure strictly above the threshold, buy dominance and close above VWAP target `+Volume`; sell dominance and close below VWAP target `−Volume`. This can reverse a filled position.

Wilder ATR is captured at entry and risk levels use the actual average fill. Each `ProfitTargetLong`, `StopLossLong`, `ProfitTargetShort` and `StopLossShort` is a percentage of ATR: 100 means one ATR, not 100% of price. Later completed candles test high/low against fixed levels; stop has priority if both are touched. A market order closes the full position after the candle. These are estimated volume and candle-based exits, not aggressor-side trade data or intrabar protective orders.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `Length` | `20` |
| `StdDev` | `2` |
| `AtrLength` | `14` |
| `ProfitTargetLong` | `100` |
| `StopLossLong` | `1` |
| `ProfitTargetShort` | `100` |
| `StopLossShort` | `5` |
| `CandleType` | `00:01:00` |
