# Parabolic SAR Distance Breakout

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

交易 Parabolic SAR 的统计突破；方向与离场条件见公式。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。指标与完整统计窗口均须形成；入场要求标准差非零。统计包含当前样本，采用总体标准差。

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SAR(Acceleration, step=0.02, max=MaxAcceleration)
x+ = max(D,0)
x− = max(-D,0)
μ+,σ+ = mean(x+,n), SD(x+,n)
μ−,σ− = mean(x−,n), SD(x−,n)

L: D > 0 ∧ x+ > μ+ + k × σ+
S: D < 0 ∧ x− > μ− + k × σ−
X_L: x+ < μ+
X_S: x− < μ−
```

n 和 k 分别为下列窗口与倍数参数。

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

不另设止损或止盈；上述离场信号以市价单全平。

## 默认参数

```text
Acceleration = 0.02
MaxAcceleration = 0.2
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## 源代码

[C#](CS/ParabolicSarDistanceBreakoutStrategy.cs) | [Python](PY/parabolic_sar_distance_breakout_strategy.py)
