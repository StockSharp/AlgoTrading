# Bollinger Band Width Breakout

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

交易 Bollinger Bands 的统计突破；方向与离场条件见公式。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。指标与完整统计窗口均须形成；入场要求标准差非零。统计包含当前样本，采用总体标准差。

```text
n = AvgPeriod
k = Multiplier
P = SMA(C, BollingerLength)
x = 2 × BollingerDeviation × SD(C, BollingerLength)
ATR₀ = ATR(BollingerLength)[t₀]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > P
S: x > B+ ∧ C < P
X_L: x ≤ μ ∨ C ≤ E - StopMultiplier × ATR₀
X_S: x ≤ μ ∨ C ≥ E + StopMultiplier × ATR₀
```

n 和 k 分别为下列窗口与倍数参数。

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

ATR 距离在入场信号时固定。止损从实际平均成交价计算，在已完成蜡烛收盘时检查并市价平仓，不跟踪移动。不设止盈。

## 默认参数

```text
BollingerLength = 20
BollingerDeviation = 2.0
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopMultiplier = 2
```

## 源代码

[C#](CS/BollingerWidthBreakoutStrategy.cs) | [Python](PY/bollinger_band_width_breakout_strategy.py)
