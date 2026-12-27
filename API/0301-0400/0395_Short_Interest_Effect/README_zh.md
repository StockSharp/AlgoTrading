# 空头兴趣效应

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## 交易规则

买入分数最高的 K 个，做空最低的 K 个，每个仓位预算为 Capital/(2K)。两组不重叠；全部同分时目标为空仓。目标保持到下次计划决策，不添加隐含止损或止盈。

按月在首次满足条件的同步确定足上调仓。

```text
days_to_cover = SharesShort / AverageDailyVolume
score = -days_to_cover; L = top(K, score); S = bottom(K, score)
```

所有不同输入证券必须具备相同开盘时刻的确定足。C_d 表示更早 UTC 日期的最后收盘，价格评分排除当天。分数相同时按证券 ID 排序。Capital 是共同计价货币的固定总预算，MinTradeUsd 要求美元兼容价格。目标数量向下取整到原生步长；小额调整跳过，全平不受最小金额限制。先卖后买，并在后续下单前跟踪实际成交及全部待处理交易腿。

`C_d[-n]` 是 C_d 之前 n 个已观测日线交易时段的终值。排名仅用较早日期；`crosses above/below` 比较当前与前一已形成值，单纯相等不构成交叉。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `FactorHistoryFile` | `null` — 必需路径 |
| `MaxAge` | `120 d` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## 数据与执行

`FactorHistoryFile`

CSV 使用下方标题、UTC .NET O 时间、正数因子和唯一发布时间/证券组合，SharesShort 可为零。决策读取不晚于实际同步足收盘、且未超过 MaxAge 的最新发布。缺少有效数据会延后新配置，并在调仓时清除旧目标。文件经过校验，不从 OHLC 推造因子。

```csv
PublishedAt,SecurityId,SharesShort,AverageDailyVolume
```

[C#](CS/ShortInterestEffectStrategy.cs) · [Python](PY/short_interest_effect_strategy.py)

这些是可执行的交易规则，并非盈利声明。日历测试把完整 BTC/TON 存档足放到指定日期验证机制，不代表股票、基金、外汇、商品或决算的历史收益。
