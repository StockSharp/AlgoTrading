# Parabolic SAR Sentiment Divergence

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
s=SAR(StartAf,MaxAf); div=divergence(H,L,published Sentiment,DivergenceLookback)
best=max(closed C since fill) for long; min(closed C since fill) for short

L_entry: div > 0 AND C > s
S_entry: div < 0 AND C < s
X_L: C < s OR C <= 0.98*best OR C >= 1.02*E
X_S: C > s OR C >= 1.02*best OR C <= 0.98*E
```

背离比较当前蜡烛之前两个互不重叠的 DivergenceLookback 窗口。更低的价格低点配合该点更高的振荡值为看涨；更高的价格高点配合该点更低的振荡值为看跌。相同极值取较早者，看涨背离优先。

请提供具有以下 CSV 标题的 SignalHistoryFile。PublishedAt 是 .NET O 格式的 UTC 时间，含七位小数及 Z。仅采用不晚于蜡烛 OpenTime 且未超过 SignalMaxAge 的最新发布值。Sentiment 范围为 [-1,1]，IV 必须为正，OI 和看跌/看涨比率非负。无效行及同一证券/发布时间的重复记录会阻止启动。缺失或过期数据禁止入场并平掉现有仓位；不会从 OHLC 伪造因子。

```csv
PublishedAt,SecurityId,Sentiment
```

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

`CooldownBars`

2% 跟踪止损和 2% 止盈在蜡烛完成时检查并以市价执行。跟踪基准从实际成交价开始，只随有利的收盘价移动；不设置蜡烛内的原生保护订单。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `StartAf` | `0.02m` |
| `MaxAf` | `0.2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |
| `DivergenceLookback` | `5` |

## 源代码

[C#](CS/ParabolicSarSentimentDivergenceStrategy.cs) | [Python](PY/parabolic_sar_sentiment_divergence_strategy.py)
