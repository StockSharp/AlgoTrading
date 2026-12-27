# Donchian Hurst Exponent

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
n=HurstPeriod; path=sum(abs(C[j]-C[j-1])); range=max(C)-min(C)
FDI=clamp(1+log(path/range)/log(2*(n-1)),1,2); Hproxy=2-FDI
FDI=1.5 if path=0 OR range=0; mid=(U[t-1]+D[t-1])/2

L_entry: Hproxy > HurstThreshold AND C > U[t-1]
S_entry: Hproxy > HurstThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = StopLossPercent %
```

## Default parameters

| Parameter | Default |
|---|---|
| `DonchianPeriod` | `20` |
| `HurstPeriod` | `100` |
| `HurstThreshold` | `0.5m` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/DonchianHurstStrategy.cs) | [Python](PY/donchian_hurst_strategy.py)
