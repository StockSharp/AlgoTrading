# ETH/USDT EMA Crossover Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

使用配置的 Security，ETH/USDT 名称不会硬编码交易符号。每次入场必须出现实际快慢 EMA 交叉，并满足趋势、RSI、ATR、成交量的所有条件。完整确认的反向信号会反转仓位。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
F = EMA(C,FastEmaPeriod)
Q = EMA(C,SlowEmaPeriod)
T = EMA(C,TrendEmaPeriod)
R = RSI(C,RsiPeriod)
A = ATR(AtrPeriod)
G = A > SMA(A,AtrAveragePeriod) ∧ V > SMA(V,VolumePeriod)

L: G ∧ F[t−1] ≤ Q[t−1] ∧ F[t] > Q[t] ∧ C > T ∧ R > 30
S: G ∧ F[t−1] ≥ Q[t−1] ∧ F[t] < Q[t] ∧ C < T ∧ R < 70
X_L: S ⇒ -Volume
X_S: L ⇒ +Volume
```

反向信号将实际仓位调整为相反方向的完整 Volume；从 +Volume 反转至 -Volume 需下单 2 × Volume。同向信号不加仓。

不另设止损或止盈；上述离场信号以市价单全平。

## 默认参数

```text
FastEmaPeriod = 20
SlowEmaPeriod = 50
TrendEmaPeriod = 200
RsiPeriod = 14
AtrPeriod = 14
AtrAveragePeriod = 10
VolumePeriod = 20
CandleType = 1 min
```

## 源代码

[C#](CS/EthUsdtEmaCrossoverStrategy.cs) | [Python](PY/eth_usdt_ema_crossover_strategy.py)
