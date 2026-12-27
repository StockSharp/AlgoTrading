# Seasonality Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

SeasonalityHistoryFile 为必需的 UTF-8 CSV，表头为 SecurityId,Month,Open,Close。Month 格式 yyyy-MM，数字用小数点且价格须为正。所选证券月份重复或行格式错误将阻止启动；其他证券行被忽略。S 为之前 SeasonalityLookbackYears=10 年同一日历月份收益均值，至少需 MinimumSeasonalSamples=2 个样本，排除当年及未来观测。0.5 阈值单位为百分点。Momentum 完全形成后才输入 SMA；季节历史不足时不开新仓。信号订单后 120 根暂停对所有信号决策（含信号离场）生效，独立本地原生 2% 止损仍有效。须提供真实月度观测，不使用固定季节评分表。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
M[t] = C[t] - C[t−MomentumPeriod]
A = SMA(M,MomentumPeriod)
S = mean(100 × (Close_month/Open_month - 1))
G_L = S ≥ SeasonalityThreshold
G_S = S ≤ -SeasonalityThreshold

L: G_L ∧ M > A
S: G_S ∧ M < A
X_L: ¬G_L ∨ M < A
X_S: ¬G_S ∨ M > A
```

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

本地原生止损基于实际入场成交价与下列百分比参数，监控买卖报价并以市价单全平。成交价可能偏离触发价。不设止盈。 `StopLossPercent`.

## 默认参数

```text
SeasonalityHistoryFile = 必需的 UTF-8 CSV
MinimumSeasonalSamples = 2
SeasonalityLookbackYears = 10
MomentumPeriod = 14
SeasonalityThreshold = 0.5
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## 源代码

[C#](CS/SeasonalityAdjustedMomentumStrategy.cs) | [Python](PY/seasonality_adjusted_momentum_strategy.py)
