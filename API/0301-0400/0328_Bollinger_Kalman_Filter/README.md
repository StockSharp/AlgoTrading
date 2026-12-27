# Bollinger Kalman Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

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

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

After a signal order, SignalCooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`SignalCooldownBars`

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = 1 %
TP = 2 %
```

## Default parameters

| Parameter | Default |
|---|---|
| `BollingerLength` | `20` |
| `BollingerDeviation` | `2.0m` |
| `KalmanQ` | `0.01m` |
| `KalmanR` | `0.1m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `3` |

## Source

[C#](CS/BollingerKalmanFilterStrategy.cs) | [Python](PY/bollinger_kalman_filter_strategy.py)
