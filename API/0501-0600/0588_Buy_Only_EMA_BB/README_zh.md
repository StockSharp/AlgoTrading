# Buy Only EMA BB Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

策略只买入。带中心为 `EMA(close, EmaLength)`，距离为 `BandDeviation × population standard deviation(close, EmaLength)`，包含当前 K 线。空仓且未被阻止时，收盘严格高于 EMA、标准差非零则买入 `Volume`。信号下轨冻结为初始止损。止盈为实际平均入场价加 `RewardRiskRatio × max(0, 实际入场价 − 初始止损)`。

后续完成 K 线先以 low 检查旧止损，再以 high 检查固定止盈，同时触及则止损优先。收盘严格高于上轨时，在退出检查之后启动 EMA 跟踪，止损只能升不能降。止盈后阻止再入场，直到随后收盘严格低于 EMA；止损不产生该阻止。退出是 K 线完成后全仓市价单，不是盘中保护单。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `EmaLength` | `40` |
| `BandDeviation` | `0.7` |
| `RewardRiskRatio` | `3` |
| `CandleType` | `00:01:00` |
