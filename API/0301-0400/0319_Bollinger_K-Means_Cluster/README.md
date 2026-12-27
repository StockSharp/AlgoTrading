# Bollinger K-Means Cluster

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
B = Bollinger(C,BollingerLength,BollingerDeviation)
f = [C, RSI(14)/100, V]; z = Lloyd3(f,KMeansHistoryLength)
buffer = max(0.1*ATR(14),PriceStep)

L_entry: C < B.lower-buffer AND z = -1
S_entry: C > B.upper+buffer AND z = +1
X_L: C > B.middle
X_S: C < B.middle
```

Lloyd3 is actual three-cluster K-means on the full rolling feature window. Each feature is min-max normalized (constant feature = 0.5). Seeds are the first, median and last rows sorted by feature0+feature1, then feature2. Squared Euclidean assignment and centroid means iterate to unchanged centers or 32 iterations; empty clusters retain their centers. The latest row's cluster is ranked by the same centroid ordering: low=-1, middle=0, high=+1.

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = 2 %
TP = 2 %
```

## Default parameters

| Parameter | Default |
|---|---|
| `BollingerLength` | `20` |
| `BollingerDeviation` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `KMeansHistoryLength` | `50` |

## Source

[C#](CS/BollingerKMeansStrategy.cs) | [Python](PY/bollinger_kmeans_strategy.py)
