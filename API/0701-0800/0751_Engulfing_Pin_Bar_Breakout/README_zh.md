# Engulfing & Pin Bar Breakout Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

信号为紧邻前一根蜡烛，仅下一根已完成收盘可确认突破其高低点。针形线实体须非零，一侧影线至少为实体两倍，另一侧不超过实体。吞没比较方向相反的两根实体，允许边界相等。止损固定在信号另一端；止盈按实际平均建仓风险计算，默认多头 5R、空头 4R。

RiskPercent 为资金比例，0.02 表示 2%。数量依据 Portfolio.CurrentValue 及确认收盘至信号止损的距离计算，上限为 Volume，并向下取整到 VolumeStep。结果为零不下单；成交跳空可能改变实际风险。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
b = |C - O| > 0
w− = min(C,O) - L
w+ = H - max(C,O)
Pin+ = w− ≥ 2b ∧ w+ ≤ b
Pin− = w+ ≥ 2b ∧ w− ≤ b
Engulf+ = C[t−1] < O[t−1] ∧ C > O ∧ O ≤ C[t−1] ∧ C ≥ O[t−1]
Engulf− = C[t−1] > O[t−1] ∧ C < O ∧ O ≥ C[t−1] ∧ C ≤ O[t−1]
D = |E - P_stop|
Q = floor(min(Volume, Cash × RiskPercent / |C - P_stop|) / VolumeStep) × VolumeStep

L: (Pin+ ∨ Engulf+)[t−1] ∧ C[t] > H[t−1]
S: (Pin− ∨ Engulf−)[t−1] ∧ C[t] < L[t−1]
X_L: C ≤ L_signal ∨ C ≥ E + LongProfitRatio × D
X_S: C ≥ H_signal ∨ C ≤ E - ShortProfitRatio × D
```

仅在已完成蜡烛收盘时检查离场价位，以市价单平掉实际全部仓位；仅盘中触及不会触发，也不保证在该价位成交。

## 默认参数

```text
LongProfitRatio = 5
ShortProfitRatio = 4
RiskPercent = 0.02
CandleType = 1 min
```

## 源代码

[C#](CS/EngulfingPinBarBreakoutStrategy.cs) | [Python](PY/engulfing_pin_bar_breakout_strategy.py)
