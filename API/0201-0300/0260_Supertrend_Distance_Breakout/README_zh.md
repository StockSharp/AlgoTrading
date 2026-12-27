# Supertrend Distance Breakout

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

策略分别统计价格高于和低于 Supertrend 的距离。距离突破该侧的正常范围时入场，回落至该侧均值以下时平仓。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。指标与完整统计窗口均须形成；入场要求标准差非零。统计包含当前样本，采用总体标准差。

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SuperTrend(SupertrendPeriod, SupertrendMultiplier)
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

即使距离仍高于均值，2% 的止损也会生效。本地保护从实际入场成交价计算，监控买卖报价并以市价全部平仓。成交价可能与触发价不同。

## 默认参数

```text
SupertrendPeriod = 10
SupertrendMultiplier = 3
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## 源代码

[C#](CS/SupertrendDistanceBreakoutStrategy.cs) | [Python](PY/supertrend_distance_breakout_strategy.py)
