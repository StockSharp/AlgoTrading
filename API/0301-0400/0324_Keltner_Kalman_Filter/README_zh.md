# Keltner Kalman Filter

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
p = EMA(C,EmaPeriod); a=ATR(AtrPeriod)
x = scalar Kalman(C,KalmanProcessNoise,KalmanMeasurementNoise)
slope = OLS(x[t-9..t])

L_entry: C > p+AtrMultiplier*a AND slope > 0
S_entry: C < p-AtrMultiplier*a AND slope < 0
X_L: C <= p OR slope <= 0
X_S: C >= p OR slope >= 0
```

```text
x[0]=C[0]; P[0]=1
Ppred=P+Q; gain=Ppred/(Ppred+R)
x=x+gain*(C-x); P=(1-gain)*Ppred
```

新入场要求空仓；持仓时优先处理退出信号。一张市价单将实际成交仓位调整至 +Volume、-Volume 或零；订单未完成时禁止再次提交。

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = 2 %
TP = 2 %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2.0m` |
| `KalmanProcessNoise` | `0.01m` |
| `KalmanMeasurementNoise` | `0.1m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## 源代码

[C#](CS/KeltnerKalmanStrategy.cs) | [Python](PY/keltner_kalman_strategy.py)
