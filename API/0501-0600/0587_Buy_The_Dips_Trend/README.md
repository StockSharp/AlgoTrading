# Buy The Dips Trend

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

A formed fast EMA crossing strictly above the slow EMA targets `+Volume`; crossing strictly below targets `−Volume`. Previous equality can precede a crossing, but equality on the current candle does not trigger one. Defaults are EMA 50/200 on one-minute closes. A new signal reverses any opposite filled position by its full quantity.

Native `TakeProfitPercent` and `StopLossPercent` protections use actual entry fills and market exits; zero disables the corresponding protection. They can execute between signal candles. After a protective exit, the strategy stays flat until a new EMA crossing: it does not re-enter merely because the fast EMA remains on the same side.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `FastEmaPeriod` | `50` |
| `SlowEmaPeriod` | `200` |
| `TakeProfitPercent` | `0.7` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
