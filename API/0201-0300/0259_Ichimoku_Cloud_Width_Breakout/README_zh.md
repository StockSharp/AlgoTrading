# Ichimoku Cloud Width Breakout

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

当一目均衡表的云层异常变宽时，收盘价在云层上方做多，在下方做空，在云层内不开仓。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。指标与完整统计窗口均须形成；入场要求标准差非零。统计包含当前样本，采用总体标准差。

```text
n = AvgPeriod
k = Multiplier
A,B = Ichimoku(TenkanPeriod, KijunPeriod, SenkouSpanBPeriod)
x = |A - B|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > max(A,B)
S: x > B+ ∧ C < min(A,B)
X_L: x ≤ μ
X_S: x ≤ μ
```

n 和 k 分别为下列窗口与倍数参数。

A 和 B 为 StockSharp Ichimoku 指标的位移 Senkou 值。价格位于云层内部时不允许入场。

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

止损距离为 `StopLoss`%，止盈为 2%。本地保护从实际入场成交价计算，监控买卖报价并以市价全部平仓。成交价可能与触发价不同。

## 默认参数

```text
TenkanPeriod = 9
KijunPeriod = 26
SenkouSpanBPeriod = 52
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopLoss = 2.0
```

## 源代码

[C#](CS/IchimokuWidthBreakoutStrategy.cs) | [Python](PY/ichimoku_width_breakout_strategy.py)
