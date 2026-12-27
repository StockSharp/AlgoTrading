# Buy The Dips Trend

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

指标就绪后，快 EMA 严格上穿慢 EMA，目标 `+Volume`；严格下穿，目标 `−Volume`。前一根相等可以构成交叉，当前相等不触发。默认以一分钟收盘计算 EMA 50/200。新信号会以完整差额反转实际成交的反向仓位。

原生 `TakeProfitPercent`、`StopLossPercent` 以实际入场成交为基准，使用市价退出；零关闭对应保护。保护可在信号 K 线之间执行。保护退出后保持空仓，直到新的 EMA 交叉，不因快 EMA 仍在同侧而再次入场。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `FastEmaPeriod` | `50` |
| `SlowEmaPeriod` | `200` |
| `TakeProfitPercent` | `0.7` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
