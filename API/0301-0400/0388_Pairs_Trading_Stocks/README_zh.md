# 股票配对交易策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

```text
Pairs = ["firstId|secondId", ...]; empty Pairs => Security + Security2Id; pairs must not share instruments
ratio = price_1 / price_2; z = (ratio - SMA(ratio, WindowLength)) / SD_population(ratio, WindowLength)
z <= -EntryThreshold => L1 + S2; z >= EntryThreshold => S1 + L2
X_pair: long_ratio AND z >= -ExitThreshold; short_ratio AND z <= ExitThreshold
X_pair: sum(position_i * (price_i - actual_average_entry_i)) <= -sum(abs(position_i) * actual_average_entry_i) * StopLoss / 100
budget_per_leg = Capital / (2 * count(Pairs)); each pair keeps independent ratio/cooldown state
```

所有不同输入证券必须具备相同开盘时刻的确定足。C_d 表示更早 UTC 日期的最后收盘，价格评分排除当天。分数相同时按证券 ID 排序。Capital 是共同计价货币的固定总预算，MinTradeUsd 要求美元兼容价格。目标数量向下取整到原生步长；小额调整跳过，全平不受最小金额限制。先卖后买，并在后续下单前跟踪实际成交及全部待处理交易腿。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

`C_d[-n]` 是 C_d 之前 n 个已观测日线交易时段的终值。排名仅用较早日期；`crosses above/below` 比较当前与前一已形成值，单纯相等不构成交叉。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `Security2Id` | `TONUSDT@BNBFT` |
| `WindowLength` | `20` |
| `EntryThreshold` | `1.2` |
| `ExitThreshold` | `0.3` |
| `CooldownBars` | `6` |
| `StopLoss` | `3` |
| `CandleType` | `4 h` |
| `Pairs` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## 数据与执行

[C#](CS/PairsTradingStocksStrategy.cs) · [Python](PY/pairs_trading_stocks_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
