# Williams R Momentum

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
w = Williams %R(WilliamsRPeriod); m = C[t]-C[t-MomentumPeriod]
mu = SMA(m,MomentumPeriod)

L_entry: w < WilliamsROversold AND m > mu
S_entry: w > WilliamsROverbought AND m <= mu
X_L: w > -50
X_S: w < -50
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
| `WilliamsRPeriod` | `14` |
| `MomentumPeriod` | `14` |
| `WilliamsROversold` | `-80m` |
| `WilliamsROverbought` | `-20m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/WilliamsPercentRWithMomentumStrategy.cs) | [Python](PY/williams_percent_r_with_momentum_strategy.py)
