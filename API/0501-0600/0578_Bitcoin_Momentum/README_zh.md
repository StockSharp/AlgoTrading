# Bitcoin Momentum
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

仅做多的动量策略，使用已完成高周期 EMA。高周期必须是基础周期的整数倍。UTC 区间只有在全部基础 K 线及结束边界齐全时才计入；七日区间从周一开始。默认需要 20 个完整星期预热，因此一个月的历史无法验证默认入场。

入场要求 EMA、ATR 和高点窗口均已就绪，已完成基础收盘价高于高周期 EMA，且开盘时间在含首尾的 UTC 日期范围内。谨慎条件明确为：基础 K 线收阴，**同时** ATR 高于前一个就绪值。谨慎时禁止入场。空仓时目标为 `+Volume`。

初始跟踪线为 `highest(high, TrailStopLookback) − ATR × TrailStopMultiplier`。持仓先检查上一根 K 线的跟踪线，随后才以 `max(previousTrail, newLevel)` 上移，绝不放宽。已完成收盘价触及或低于跟踪线、低于已完成高周期 EMA，或超过 `EndTime` 时，平掉全部实际仓位。这些是收盘退出，不是盘中原生止损。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1.00:00:00` |
| `HigherCandleType` | `7.00:00:00` |
| `EmaLength` | `20` |
| `AtrLength` | `5` |
| `TrailStopLookback` | `7` |
| `TrailStopMultiplier` | `0.2` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `EndTime` | `2099-01-01T00:00:00Z` |
