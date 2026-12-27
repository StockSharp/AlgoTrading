# Bollinger and Stochastic Trailing Stop Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

入场同时使用包含当前 K 线的布林带（`SMA(close) ± BollingerMultiplier × 总体标准差`）及随机指标 %K。原始 %K 为 `100 × (close − 最低 low) / (最高 high − 最低 low)`，窗口为 `StochasticLength`；零范围时取 50，再以 `StochasticSmoothing` 的 SMA 平滑。空仓时，收盘低于下轨且 %K 低于 `Oversold` 买入；高于上轨且 %K 高于 `Overbought` 卖空。

初始跟踪止损以实际平均入场成交价减/加入场时的 `AtrMultiplier × WilderATR(AtrLength)`。后续每根完成的 K 线先用收盘检查旧止损；若未退出，再以入场以来最佳收盘和当前 ATR 更新止损，且只能收紧。退出在 K 线完成后以市价平掉全部实际仓位；不执行盘中止损，也不直接反转持仓。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `StochasticLength` | `14` |
| `StochasticSmoothing` | `3` |
| `Oversold` | `20` |
| `Overbought` | `80` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `CandleType` | `00:01:00` |
