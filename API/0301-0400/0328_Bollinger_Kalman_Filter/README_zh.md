# Bollinger Kalman Filter

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
B=Bollinger(C,BollingerLength,BollingerDeviation)
x=scalar Kalman(C,KalmanQ,KalmanR), warmup=10

L_entry: L <= B.lower AND x > x[t-1]
S_entry: H >= B.upper AND x < x[t-1]
X_L: C >= B.middle
X_S: C <= B.middle
```

```text
x[0]=C[0]; P[0]=1
Ppred=P+Q; gain=Ppred/(Ppred+R)
x=x+gain*(C-x); P=(1-gain)*Ppred
```

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

信号订单后，SignalCooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

`SignalCooldownBars`

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = 1 %
TP = 2 %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerDeviation` | `2.0m` |
| `KalmanQ` | `0.01m` |
| `KalmanR` | `0.1m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `3` |

## 源代码

[C#](CS/BollingerKalmanFilterStrategy.cs) | [Python](PY/bollinger_kalman_filter_strategy.py)
