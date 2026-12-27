# Enhanced Range Filter Strategy with ATR TP/SL

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

两级区间 EMA 形成后，以收盘价初始化自适应过滤线。入场必须穿越过滤线并同时满足成交量、RSI、EMA、ATR 条件。ATR 距离固定于信号时，止损止盈从实际平均成交价计算。这是收盘检查，并非原生盘中止损单。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
d[t] = |C[t]-C[t−1]|
r[t] = RangeMultiplier × EMA(EMA(d,RangePeriod),2×RangePeriod−1)
f[t] = C[t] > f[t−1] ? max(f[t−1],C[t]-r[t]) : min(f[t−1],C[t]+r[t])
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ RsiLower ≤ RSI(C,RsiPeriod) ≤ RsiUpper ∧ A > MinimumAtrRatio × SMA(A,AtrAveragePeriod)
D_SL = StopLossMultiplier × A[t₀]
D_TP = TakeProfitMultiplier × A[t₀]

L: G ∧ C[t−1] ≤ f[t−1] ∧ C[t] > f[t] ∧ EMA(C,FastEmaPeriod) > EMA(C,SlowEmaPeriod)
S: G ∧ C[t−1] ≥ f[t−1] ∧ C[t] < f[t] ∧ EMA(C,FastEmaPeriod) < EMA(C,SlowEmaPeriod)
X_L: C ≤ E - D_SL ∨ C ≥ E + D_TP
X_S: C ≥ E + D_SL ∨ C ≤ E - D_TP
```

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

仅在已完成蜡烛收盘时检查离场价位，以市价单平掉实际全部仓位；仅盘中触及不会触发，也不保证在该价位成交。

## 默认参数

```text
RangePeriod = 20
RangeMultiplier = 2
AtrPeriod = 14
RsiPeriod = 14
RsiLower = 40
RsiUpper = 60
FastEmaPeriod = 9
SlowEmaPeriod = 21
VolumePeriod = 20
AtrAveragePeriod = 20
MinimumAtrRatio = 1
TakeProfitMultiplier = 3
StopLossMultiplier = 1.5
CandleType = 1 min
```

## 源代码

[C#](CS/EnhancedRangeFilterAtrTpSlStrategy.cs) | [Python](PY/enhanced_range_filter_atr_tp_sl_strategy.py)
