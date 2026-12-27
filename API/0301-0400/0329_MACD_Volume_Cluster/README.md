# MACD Volume Cluster

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
h=MACD(FastMacdPeriod,SlowMacdPeriod)-EMA(MACD,MacdSignalPeriod)
spike=V > SMA(V,VolumePeriod)+VolumeDeviationFactor*SD(V,VolumePeriod)

L_entry: h > 0 AND spike
S_entry: h < 0 AND spike
X_L: h < 0
X_S: h > 0
```

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = 1 %
TP = 2 %
```

## Default parameters

| Parameter | Default |
|---|---|
| `FastMacdPeriod` | `12` |
| `SlowMacdPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `VolumePeriod` | `20` |
| `VolumeDeviationFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/MacdVolumeClusterStrategy.cs) | [Python](PY/macd_volume_cluster_strategy.py)
