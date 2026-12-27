# Stochastic Implied Volatility Skew

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

策略将看跌与看涨期权的隐含波动率之差与其均值比较。价差高于均值且随机指标 K 偏低时做多，反向组合做空。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
Kraw=100*(C-lowest(L,StochLength))/(highest(H,StochLength)-lowest(L,StochLength))
K=SMA(Kraw,StochK); D=SMA(K,StochD)
skew=published PutIv-published CallIv; mean=SMA(skew,IvPeriod)

L_entry: K < 25 AND skew > mean
S_entry: K > 75 AND skew < mean
X_L: K >= 50
X_S: K <= 50
```

交易前 K 和 D 两个平滑窗口均须形成。

请提供具有以下 CSV 标题的 SignalHistoryFile。PublishedAt 是 .NET O 格式的 UTC 时间，含七位小数及 Z。仅采用不晚于蜡烛 OpenTime 且未超过 SignalMaxAge 的最新发布值。Sentiment 范围为 [-1,1]，IV 必须为正，OI 和看跌/看涨比率非负。无效行及同一证券/发布时间的重复记录会阻止启动。缺失或过期数据禁止入场并平掉现有仓位；不会从 OHLC 伪造因子。

```csv
PublishedAt,SecurityId,CallIv,PutIv
```

新入场要求空仓；持仓时优先处理退出信号。一张市价单将实际成交仓位调整至 +Volume、-Volume 或零；订单未完成时禁止再次提交。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

`CooldownBars`

本地保护从实际入场成交价计算，监控买卖报价并以市价全部平仓。成交价可能与触发价不同。

```text
SL = StopLoss %
TP = 2%
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `StochLength` | `14` |
| `StochK` | `3` |
| `StochD` | `3` |
| `IvPeriod` | `20` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## 源代码

[C#](CS/StochasticImpliedVolatilitySkewStrategy.cs) | [Python](PY/stochastic_implied_volatility_skew_strategy.py)
