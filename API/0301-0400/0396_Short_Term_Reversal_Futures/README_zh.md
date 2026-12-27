# 期货短期反转

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

买入分数最高的 K 个，做空最低的 K 个，每个仓位预算为 Capital/(2K)。两组不重叠；全部同分时目标为空仓。目标保持到下次计划决策，不添加隐含止损或止盈。

每日决策，只使用较早日期的收盘价。

```text
score = -(C_d / C_d[-LookbackPeriod] - 1); L = top(K, score); S = bottom(K, score)
```

所有不同输入证券必须具备相同开盘时刻的确定足。C_d 表示更早 UTC 日期的最后收盘，价格评分排除当天。分数相同时按证券 ID 排序。Capital 是共同计价货币的固定总预算，MinTradeUsd 要求美元兼容价格。目标数量向下取整到原生步长；小额调整跳过，全平不受最小金额限制。先卖后买，并在后续下单前跟踪实际成交及全部待处理交易腿。

`C_d[-n]` 表示 `C_d` 之前第 n 个交易日的收盘价。线性期货的每张合约价值为当前价格乘以 `Security.Multiplier`（缺失时取 1）。每个品种的预算除以合约价值后按数量步长向下取整。`MinTradeUsd` 也使用同一乘数。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `LookbackPeriod` | `5` |
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## 数据与执行

[C#](CS/ShortTermReversalFuturesStrategy.cs) · [Python](PY/short_term_reversal_futures_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
