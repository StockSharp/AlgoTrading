# Ichimoku Cloud Width Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

交易 Ichimoku 返回滚动偏差区间的过程；方向与离场条件见公式。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。指标与完整统计窗口均须形成；入场要求标准差非零。统计包含当前样本，采用总体标准差。

```text
n = LookbackPeriod
k = DeviationMultiplier
A,B = Ichimoku(TenkanPeriod, KijunPeriod, SenkouSpanBPeriod)
x = |A - B|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: (R− ∨ R+) ∧ C > max(A,B)
S: (R− ∨ R+) ∧ C < min(A,B)
X_L: x ≥ μ
X_S: x ≤ μ
```

n 和 k 分别为下列窗口与倍数参数。R− / R+ 表示从前一根蜡烛的下轨之外 / 上轨之外返回当前区间，而非仍处于极值区时入场。

A 和 B 为 StockSharp Ichimoku 指标的位移 Senkou 值。价格位于云层内部时不允许入场。

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

本地原生止损基于实际入场成交价与下列百分比参数，监控买卖报价并以市价单全平。成交价可能偏离触发价。不设止盈。 `StopLossPercent`.

## 默认参数

```text
TenkanPeriod = 9
KijunPeriod = 26
SenkouSpanBPeriod = 52
LookbackPeriod = 20
DeviationMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
CandleType = 5 min
```

## 源代码

[C#](CS/IchimokuCloudWidthMeanReversionStrategy.cs) | [Python](PY/ichimoku_cloud_width_mean_reversion_strategy.py)
