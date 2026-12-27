# RSI CCI Williams %R

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

三个振荡器必须在同一根已完成蜡烛同时满足阈值。仅空仓入场。本地原生止盈止损基于实际成交，监控买卖报价并市价平仓；默认止盈 2%、止损 1%、45 分钟蜡烛。反向指标条件本身不反转持仓。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
R = RSI(C,RsiPeriod)
K = CCI(CciPeriod)
W = WilliamsR(WilliamsRPeriod)

L: R < RsiOversold ∧ K < CciOversold ∧ W < WilliamsOversold
S: R > RsiOverbought ∧ K > CciOverbought ∧ W > WilliamsOverbought
X_L: bid ≤ E×(1-StopLossPercent/100) ∨ bid ≥ E×(1+TakeProfitPercent/100)
X_S: ask ≥ E×(1+StopLossPercent/100) ∨ ask ≤ E×(1-TakeProfitPercent/100)
```

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

## 默认参数

```text
RsiPeriod = 14
CciPeriod = 20
WilliamsRPeriod = 14
RsiOversold = 30
RsiOverbought = 70
CciOversold = -100
CciOverbought = 100
WilliamsOversold = -80
WilliamsOverbought = -20
TakeProfitPercent = 2
StopLossPercent = 1
CandleType = 45 min
```

## 源代码

[C#](CS/RsiCciWilliamsRStrategy.cs) | [Python](PY/rsi_cci_williams_r_strategy.py)
