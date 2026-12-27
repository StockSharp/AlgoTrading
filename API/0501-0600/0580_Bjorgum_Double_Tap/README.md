# Bjorgum Double Tap
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades confirmed double bottoms and double tops. A strict pivot needs `PivotLength` finished candles on each side. Only confirmed alternating low–high–low or high–low–high triples are eligible; successive pivots of the same kind retain the more extreme value.

The middle pivot is the neckline. The outer edge is the lower bottom or higher top, and pattern height is its distance to the neckline. The two bottoms or tops must differ by no more than `PivotTolerancePercent` percent of that height. Entry requires a strict finished-close neckline crossing after confirmation: upward for a bottom, downward for a top. Each confirmed pattern can enter once, only from flat, targeting `±Volume`.

With `direction = +1` for long or `−1` for short, freeze `stop = edge + direction × height × StopLossFib / 100` and `target = neckline + direction × height × TargetFib / 100`. Zero stop retracement places it at the outer edge. Skip entries whose close has already passed the target or stop. A finished close reaching either level closes the entire actual remainder. These are fixed close-based levels, not intrabar orders.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `PivotLength` | `50` |
| `PivotTolerancePercent` | `15` |
| `TargetFib` | `100` |
| `StopLossFib` | `0` |
| `CandleType` | `00:01:00` |
