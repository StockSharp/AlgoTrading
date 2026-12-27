# Hull MA K-Means Cluster

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
h=Hull(C,HullPeriod); f=[(C/C[t-1]-1), RSI(RsiPeriod)/100,V]
z=Lloyd3(f,ClusterDataLength); distance=AtrMultiplier*ATR(AtrPeriod)[entry]

L_entry: h > h[t-1] AND z = +1
S_entry: h < h[t-1] AND z = -1
X_L: h < h[t-1] OR C <= E-distance
X_S: h > h[t-1] OR C >= E+distance
```

Lloyd3 is actual three-cluster K-means on the full rolling feature window. Each feature is min-max normalized (constant feature = 0.5). Seeds are the first, median and last rows sorted by feature0+feature1, then feature2. Squared Euclidean assignment and centroid means iterate to unchanged centers or 32 iterations; empty clusters retain their centers. The latest row's cluster is ranked by the same centroid ordering: low=-1, middle=0, high=+1.

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

The ATR distance is frozen at the entry signal. The stop is measured from the actual average fill, checked at finished candle closes and closed at market; it does not trail. There is no take profit.

## Default parameters

| Parameter | Default |
|---|---|
| `HullPeriod` | `9` |
| `ClusterDataLength` | `50` |
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2m` |

## Source

[C#](CS/HullKMeansClusterStrategy.cs) | [Python](PY/hull_kmeans_cluster_strategy.py)
