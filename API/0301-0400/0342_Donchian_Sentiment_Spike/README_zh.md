# Donchian Sentiment Spike

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

收盘价突破前一期唐奇安通道时，已公布的情绪指标必须同时出现同向异常变化。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
s=published Sentiment; mu=SMA(s,SentimentPeriod); sigma=SD(s,SentimentPeriod)
mid=(U[t-1]+D[t-1])/2

L_entry: C > U[t-1] AND s > mu+SentimentMultiplier*sigma
S_entry: C < D[t-1] AND s < mu-SentimentMultiplier*sigma
X_L: C < mid OR s < 0
X_S: C > mid OR s > 0
```

请提供具有以下 CSV 标题的 SignalHistoryFile。PublishedAt 是 .NET O 格式的 UTC 时间，含七位小数及 Z。仅采用不晚于蜡烛 OpenTime 且未超过 SignalMaxAge 的最新发布值。Sentiment 范围为 [-1,1]，IV 必须为正，OI 和看跌/看涨比率非负。无效行及同一证券/发布时间的重复记录会阻止启动。缺失或过期数据禁止入场并平掉现有仓位；不会从 OHLC 伪造因子。

```csv
PublishedAt,SecurityId,Sentiment
```

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

本地保护从实际入场成交价计算，监控买卖报价并以市价全部平仓。成交价可能与触发价不同。

```text
SL = StopLoss %
TP = 2%
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `DonchianPeriod` | `20` |
| `SentimentPeriod` | `20` |
| `SentimentMultiplier` | `2m` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## 源代码

[C#](CS/DonchianWithSentimentSpikeStrategy.cs) | [Python](PY/donchian_with_sentiment_spike_strategy.py)
