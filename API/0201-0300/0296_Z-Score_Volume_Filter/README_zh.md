# Z-Score Volume Filter

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

只有价格在放量时重回区间才入场。从下方回到区间做多，从上方回到区间做空。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。指标与完整统计窗口均须形成；入场要求标准差非零。统计包含当前样本，采用总体标准差。

```text
n = LookbackPeriod
k = ZScoreThreshold
x = C
z = (C - μ) / σ
F = V ≥ VolumeFactor × SMA(V, LookbackPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R− ∧ F
S: R+ ∧ F
X_L: z ≥ -ExitThreshold
X_S: z ≤ ExitThreshold
```

n 和 k 分别为下列窗口与倍数参数。R− / R+ 表示从前一根蜡烛的下轨之外 / 上轨之外返回当前区间，而非仍处于极值区时入场。

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

止盈和止损关于成交价对称。`StopLossPercent` 同时设置两个距离，默认为 2%。本地保护从实际入场成交价计算，监控买卖报价并以市价全部平仓。成交价可能与触发价不同。

## 默认参数

```text
LookbackPeriod = 20
ZScoreThreshold = 2.0
ExitThreshold = 0.3
VolumeFactor = 1.2
StopLossPercent = 2
CooldownBars = 100
CandleType = 5 min
```

## 源代码

[C#](CS/ZScoreVolumeFilterStrategy.cs) | [Python](PY/zscore_volume_filter_strategy.py)
