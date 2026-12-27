# Entry Fragger Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

计数为信号之前的连续实体方向。空头规则按策略定义，要求阴线仍收于上方云线之上。IsReverseEnabled=false 时反向信号仅平掉持仓，不立即反转；之后空仓仍可重新入场。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
F = EMA(C,EmaPeriod)
U = F + SD(C,DeviationPeriod)/4
N_red = consecutive(C < O)[t−1]
N_green = consecutive(C > O)[t−1]

L: N_red ≥ BuySignalAccuracy ∧ C[t−1] < F[t−1] ∧ C > O ∧ C > U
S: N_green ≥ SellSignalAccuracy ∧ C[t−1] > O[t−1] ∧ C < O ∧ C > U
X_L: S
X_S: L
```

反向信号将实际仓位调整为相反方向的完整 Volume；从 +Volume 反转至 -Volume 需下单 2 × Volume。同向信号不加仓。

不另设止损或止盈；上述离场信号以市价单全平。

## 默认参数

```text
BuySignalAccuracy = 2
SellSignalAccuracy = 2
EmaPeriod = 50
DeviationPeriod = 20
IsReverseEnabled = true
CandleType = 1 min
```

## 源代码

[C#](CS/EntryFraggerStrategy.cs) | [Python](PY/entry_fragger_strategy.py)
