# Ichimoku Volume Cluster

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
T,K,A,B = Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
spike = V > SMA(V,VolumeAvgPeriod) + VolumeStdDevMultiplier*SD(V,VolumeAvgPeriod)

L_entry: spike AND C > max(A,B) AND T > K
S_entry: spike AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A and B are the displaced Senkou values of the StockSharp Ichimoku indicator. Price between the cloud boundaries does not permit an entry.

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

| Parameter | Default |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `VolumeAvgPeriod` | `20` |
| `VolumeStdDevMultiplier` | `2.0m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## Source

[C#](CS/IchimokuVolumeClusterStrategy.cs) | [Python](PY/ichimoku_volume_cluster_strategy.py)
