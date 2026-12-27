# Correlation Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

需要两个不同证券且蜡烛周期一致。仅 OpenTime 相同的已完成收盘价格进入皮尔逊价格水平相关性；当两个流均越过时间点后，丢弃未匹配旧蜡烛。背离比较相邻已匹配价格对的单步相对收益。仅交易主证券，不建立双腿对冲。第二流是必需输入，并非自动下载的外部指数。统计使用包含当前样本的完整滚动窗口与总体标准差。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
a[t],b[t]: equal OpenTime
q = Pearson(a,b,CorrelationPeriod)
μ = mean(q,LookbackPeriod)
σ = SD(q,LookbackPeriod)
z = σ > 0 ? (q-μ)/σ : 0
D = a[t]/a[t−1] - b[t]/b[t−1]
R = z[t−1] < -DeviationThreshold ∧ z[t] ≥ -DeviationThreshold

L: R ∧ D ≤ -DivergenceThreshold
S: R ∧ D ≥ DivergenceThreshold
X_L: z ≥ -ExitThreshold ∨ D ≥ -DivergenceThreshold/2
X_S: z ≥ -ExitThreshold ∨ D ≤ DivergenceThreshold/2
```

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

本地原生止损基于实际入场成交价与下列百分比参数，监控买卖报价并以市价单全平。成交价可能偏离触发价。不设止盈。 `StopLossPercent`.

## 默认参数

```text
Security2Id = Paths.HistoryDefaultSecurity2
CorrelationPeriod = 20
LookbackPeriod = 20
DeviationThreshold = 2
ExitThreshold = 0.15
DivergenceThreshold = 0.003
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## 源代码

[C#](CS/CorrelationMeanReversionStrategy.cs) | [Python](PY/correlation_mean_reversion_strategy.py)
