# 一月晴雨表策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

```text
JanuaryReturn = last_January_close / first_January_open - 1
February: JanuaryReturn > 0 => Security; otherwise => CashSecurityId
January AND last_weekday_of_December => CashSecurityId; CashSecurityId == null => cash
target = existing_selected_quantity OR floor(Capital / price / VolumeStep) * VolumeStep
```

所有不同输入证券必须具备相同开盘时刻的确定足。C_d 表示更早 UTC 日期的最后收盘，价格评分排除当天。分数相同时按证券 ID 排序。Capital 是共同计价货币的固定总预算，MinTradeUsd 要求美元兼容价格。目标数量向下取整到原生步长；小额调整跳过，全平不受最小金额限制。先卖后买，并在后续下单前跟踪实际成交及全部待处理交易腿。

UTC 日期使用周一至周五日历，不连接交易所假日数据。计划区间内首根可用确定足触发交易，日线不能追溯至开盘成交。区间内维持入场数量，区间外全平实际仓位。按 Capital 与原生数量步长建仓，不另设止损或止盈。

`C_d[-n]` 是 C_d 之前 n 个已观测日线交易时段的终值。排名仅用较早日期；`crosses above/below` 比较当前与前一已形成值，单纯相等不构成交叉。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `CandleType` | `5 min` |
| `CashSecurityId` | `null` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## 数据与执行

[C#](CS/JanuaryBarometerStrategy.cs) · [Python](PY/january_barometer_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
