# Bollinger Band Touch with SMI and MACD Angle Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

策略只做多，使用包含当前 K 线的布林带、真正 SMI 及 MACD 柱状图的角度。在 `SmiLength` 内令 `D = close − (最高 high + 最低 low) / 2`，`R = 最高 high − 最低 low`。D、R 分别经两次 `SmiSignalLength` EMA 平滑，SMI 为 `200 × 平滑 D / 平滑 R`，零范围取零。MACD 柱状图为 `EMA(MacdFast) − EMA(MacdSlow)` 再减该差值的 `EMA(MacdSignal)`。

各角度为 `atan(当前值 − 前值) × 180 / pi`。空仓时，收盘不高于下轨、`0 < SMI 角度 < SmiAngleThreshold` 且 `0 < 柱状图角度 < MacdAngleThreshold` 买入。收盘不低于上轨则全平。所有窗口及前值必须就绪。MACD 角度使用原始报价差，取决于价格单位。默认周期一小时，无保护止损。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `SmiLength` | `14` |
| `SmiSignalLength` | `3` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `SmiAngleThreshold` | `60` |
| `MacdAngleThreshold` | `50` |
| `CandleType` | `01:00:00` |
