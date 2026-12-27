# 资产类别动量轮动

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

Capital 等分给入选领先证券，其余持仓目标为零。只允许多头；按计划的新排名替换旧持仓，不另设止损或止盈。

按月在首次满足条件的同步确定足上调仓。

```text
score = C_d / C_d[-RocLength] - 1; eligible: score > 0 AND C_d > SMA(C_d, SmaPeriod)
selected = top(TopN, eligible); empty_selection => cash
```

所有不同输入证券必须具备相同开盘时刻的确定足。C_d 表示更早 UTC 日期的最后收盘，价格评分排除当天。分数相同时按证券 ID 排序。Capital 是共同计价货币的固定总预算，MinTradeUsd 要求美元兼容价格。目标数量向下取整到原生步长；小额调整跳过，全平不受最小金额限制。先卖后买，并在后续下单前跟踪实际成交及全部待处理交易腿。

`C_d[-n]` 是 C_d 之前 n 个已观测日线交易时段的终值。排名仅用较早日期；`crosses above/below` 比较当前与前一已形成值，单纯相等不构成交叉。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `RocLength` | `14` |
| `SmaPeriod` | `30` |
| `CandleType` | `15 min` |
| `Universe` | `[]` |
| `TopN` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## 数据与执行

[C#](CS/AssetClassMomentumRotationalStrategy.cs) · [Python](PY/asset_class_momentum_rotational_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
