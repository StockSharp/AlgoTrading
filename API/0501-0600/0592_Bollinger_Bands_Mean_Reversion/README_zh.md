# Bollinger Bands Mean Reversion Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

策略买入回归均值的下跌，只持多头。布林带为包含当前 K 线的 `SMA(close, BollingerLength) ± BollingerMultiplier × population standard deviation(close, BollingerLength)`。窗口就绪后，收盘严格低于下轨时从空仓买入 `Volume`。

收盘严格高于上轨时平掉全部实际成交多头。等于任一带不触发信号。无 EMA 交叉、卖空、中轨退出或保护止损。所有入场及退出均在 K 线完成后发市价单。

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
