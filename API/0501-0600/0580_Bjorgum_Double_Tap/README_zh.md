# Bjorgum Double Tap
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

交易已确认的双底和双顶。严格枢轴需要左右各 `PivotLength` 根已完成 K 线。只考虑已确认且交替的低–高–低或高–低–高三点；连续同类枢轴只保留更极端的值。

中间枢轴为颈线，外缘为两个底中较低者或两个顶中较高者，形态高度是外缘到颈线的距离。两个底或顶之差不得超过高度的 `PivotTolerancePercent` 百分比。确认后，已完成收盘价严格向上穿过双底颈线或向下穿过双顶颈线才入场。每个已确认形态只能从空仓入场一次，目标为 `±Volume`。

多头 `direction = +1`、空头 `−1`，固定 `stop = edge + direction × height × StopLossFib / 100` 和 `target = neckline + direction × height × TargetFib / 100`。止损回撤为零时止损位于外缘。若入场收盘已越过目标或止损则跳过。已完成收盘触及任一水平时平掉全部实际剩余仓位。这些是固定收盘判断水平，不是盘中挂单。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `PivotLength` | `50` |
| `PivotTolerancePercent` | `15` |
| `TargetFib` | `100` |
| `StopLossFib` | `0` |
| `CandleType` | `00:01:00` |
