# Donchian Seasonal Filter

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
U,D = highest(H,DonchianPeriod), lowest(L,DonchianPeriod)
r[y,m] = 100*(Close[y,m]/Open[y,m]-1)
season = mean(r[y,m]) for currentYear-SeasonalDataCount <= y < currentYear
ready = count(r[y,m]) >= MinimumSeasonalSamples; mid=(U[t-1]+D[t-1])/2

L_entry: ready AND season > SeasonalThreshold AND C > U[t-1]
S_entry: ready AND season < -SeasonalThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

SeasonalityHistoryFile 的 CSV 标题为 SecurityId,Month,Open,Close，Month 格式为 yyyy-MM。价格必须为正，每个证券/月唯一。仅平均 SeasonalDataCount 年范围内以往年份的同一月份，排除当年和未来。MinimumSeasonalSamples 默认为二；不使用内置月份评分。

新入场要求空仓；持仓时优先处理退出信号。一张市价单将实际成交仓位调整至 +Volume、-Volume 或零；订单未完成时禁止再次提交。

信号订单后，SignalCooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

`SignalCooldownBars`

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = 2 %
TP = 2 %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `DonchianPeriod` | `20` |
| `SeasonalThreshold` | `0.5m` |
| `SeasonalDataCount` | `5` |
| `SignalCooldownBars` | `12` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SeasonalityHistoryFile` | `(string)null` |
| `MinimumSeasonalSamples` | `2` |

## 源代码

[C#](CS/DonchianSeasonalStrategy.cs) | [Python](PY/donchian_seasonal_filter_strategy.py)
