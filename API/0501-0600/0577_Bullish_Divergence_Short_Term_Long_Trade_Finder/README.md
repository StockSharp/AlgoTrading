# Bullish Divergence Short-Term Long Trade Finder
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Long-only price/RSI divergence strategy. Wilder RSI is calculated on finished base closes and on fully completed UTC hours. The base interval must divide one hour. Missing source bars prevent that hour from updating the filter; an incomplete hour cannot supply RSI.

A strict low pivot is confirmed only after `PivotRight` following bars and `PivotLeft` preceding neighbors. A bullish divergence requires a lower price low and higher pivot RSI, separation in `[MinPivotBars, MaxPivotBars]`, pivot RSI below `RsiBullConditionMin`, hourly RSI below `RsiHourEntryThreshold`, and the confirmation close below the previous pivot low. It buys `Volume` only from flat.

The entire actual long closes when base RSI exceeds `SellWhenRsi` or a confirmed higher price high has lower RSI within the same pivot separation range. `StartProtection` also submits a market exit when price reaches `StopLossPercent` below the actual filled entry; zero disables this stop. Pivot decisions use confirmation-time information and never move a trade back to the extremum.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `RsiLength` | `14` |
| `HourlyRsiLength` | `14` |
| `PivotLeft` | `2` |
| `PivotRight` | `2` |
| `MinPivotBars` | `5` |
| `MaxPivotBars` | `50` |
| `RsiBullConditionMin` | `40` |
| `RsiHourEntryThreshold` | `40` |
| `SellWhenRsi` | `70` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
