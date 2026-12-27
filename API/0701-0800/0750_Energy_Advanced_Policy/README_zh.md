# Energy Advanced Policy Strategy

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

政策过滤器使用手动 NewsSentiment。可选检测仅为本地价格与成交量启发式：当涨跌幅与成交量均超过阈值时，用涨跌方向覆盖情绪。成交量基准为之前 BbLength 根蜡烛的均量；不下载新闻或识别外部政策事件。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

信号仅使用新的已完成蜡烛，并等待所需指标与历史观测就绪。必须允许交易且前一订单已完成。

```text
F = EMA(C,FastLength)
Q = EMA(C,SlowLength)
R = RSI(C,RsiLength)
P = SMA(C,BbLength)
W = 200 × BbMult × SD(C,BbLength) / P
V₋ = mean(V[t−BbLength .. t−1])
Δ = 100 × (C[t]/C[t−1] - 1)
s = NewsSentiment
IsPolicyDetectionEnabled ∧ V > PolicyVolumeThreshold × V₋ ∧ |Δ| > PolicyPriceThreshold ⇒ s = sign(Δ)

L: F > Q ∧ R < RsiOverbought ∧ P > 0 ∧ W > BbSqueezePercent ∧ (¬IsNewsFilterEnabled ∨ s > 0)
S: —
X_L: R > RsiOverbought ∨ F ≤ Q
X_S: —
```

仅在空仓且允许交易时入场。市价单根据实际成交仓位调整至 +Volume、-Volume 或零；待处理订单阻止再次提交。

不另设止损或止盈；上述离场信号以市价单全平。

## 默认参数

```text
FastLength = 21
SlowLength = 55
RsiLength = 14
RsiOverbought = 70
BbLength = 20
BbMult = 2
BbSqueezePercent = 1
NewsSentiment = 0
IsNewsFilterEnabled = false
IsPolicyDetectionEnabled = false
PolicyVolumeThreshold = 2
PolicyPriceThreshold = 1
CandleType = 1 min
```

## 源代码

[C#](CS/EnergyAdvancedPolicyStrategy.cs) | [Python](PY/energy_advanced_policy_strategy.py)
