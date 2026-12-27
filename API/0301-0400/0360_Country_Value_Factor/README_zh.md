# Country Value Factor

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
asofCape[s]=latest published positive CAPE at or before candle OpenTime
selected=lowest SelectionCount asofCape; equal scores ordered by SecurityId
budget=max(Portfolio.CurrentValue,0)/SelectionCount
target[s]=floor(budget/C[s]/VolumeStep[s])*VolumeStep[s] if selected else 0

L_entry: monthly synchronized closed candles; long-only selected countries
S_entry: none
X_L: target[s] = 0 for countries leaving selection
X_S: none
```

Universe 包含国家市场交易证券的 ID，须提供真实美元价格。CapeHistoryFile 标题为 PublishedAt,SecurityId,Cape，使用 UTC .NET O 时间、正 CAPE 值和唯一证券/发布时间。CAPE 必须来自外部国家数据，不能用蜡烛虚构盈利。每次再平衡采用不晚于 OpenTime 的最新发布值，并沿用至下次有效发布。可用国家不足时暂缓分配。

所有不同证券均完成同一时间戳的蜡烛后，每个 UTC 月固定一次目标。按证券的数量步长和最小量执行。全平不受 MinTradeUsd 限制，其余不足该金额的调整被跳过。提交前先登记所有待处理订单；先减仓后买入，后续成交继续补齐目标。仅做多配置，不另设止损或止盈。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `Universe` | `Array.Empty<string>()` |
| `CapeHistoryFile` | `(string)null` |
| `SelectionCount` | `1` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## 源代码

[C#](CS/CountryValueFactorStrategy.cs) | [Python](PY/country_value_factor_strategy.py)
