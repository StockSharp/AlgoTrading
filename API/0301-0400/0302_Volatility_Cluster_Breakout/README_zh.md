# Volatility Cluster Breakout

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

所有移动统计都包含信号蜡烛，ATR 使用 Wilder 真实波幅平滑。空仓入场须同时满足高波动与轨道突破。止损固定使用信号收盘与 ATR，不随之后波动移动。信号订单后的 CooldownBars=60 仅阻止新入场，所有离场继续有效；不设止盈或追踪止损。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
M = SMA(C,PriceAvgPeriod)
σ = SD(C,PriceAvgPeriod)
A = ATR(AtrPeriod)
G = A ≥ 1.15 × SMA(A,2×AtrPeriod)
U = M + StdDevMultiplier × σ
D = M - StdDevMultiplier × σ
P_SL_long = C[t₀] - StopMultiplier × A[t₀]
P_SL_short = C[t₀] + StopMultiplier × A[t₀]

L: G ∧ A > 0 ∧ C ≥ U
S: G ∧ A > 0 ∧ C ≤ D
X_L: C ≤ M ∨ ¬G ∨ C ≤ P_SL_long
X_S: C ≥ M ∨ ¬G ∨ C ≥ P_SL_short
```

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

仅在已完成蜡烛收盘时检查离场价位，以市价单平掉实际全部仓位；仅盘中触及不会触发，也不保证在该价位成交。

## 默认参数

```text
PriceAvgPeriod = 20
AtrPeriod = 14
StdDevMultiplier = 2
StopMultiplier = 2
CooldownBars = 60
CandleType = 5 min
```

## 源代码

[C#](CS/VolatilityClusterBreakoutStrategy.cs) | [Python](PY/volatility_cluster_breakout_strategy.py)
