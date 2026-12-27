# Supertrend Reversal Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

仅已形成 Supertrend 的方向变化产生信号。CooldownBars=500 在信号订单后禁止随后 500 根已完成蜡烛新开仓，默认周期保留为 15 分钟。暂停期间反向变化仍平掉现有仓位，但不开反向腿；暂停外调整至完整反向 Volume。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
P = SuperTrend(Period,Multiplier)
u[t] = C[t] > P[t]

L: ¬u[t−1] ∧ u[t]
S: u[t−1] ∧ ¬u[t]
X_L: S ⇒ cooldown ? 0 : -Volume
X_S: L ⇒ cooldown ? 0 : +Volume
```

不另设止损或止盈；上述离场信号以市价单全平。

## 默认参数

```text
Period = 10
Multiplier = 3.0
CandleType = 15 min
CooldownBars = 500
```

## 源代码

[C#](CS/SupertrendReversalStrategy.cs) | [Python](PY/supertrend_reversal_strategy.py)
