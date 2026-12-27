# Parabolic SAR Hurst Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
s=SAR(SarAccelerationFactor,SarMaxAccelerationFactor)
n=HurstPeriod; d[j]=C[j]-mean(C); R=max(cumsum(d))-min(cumsum(d))
h=log(R/SD(C))/log(n); above=C>s

L_entry: h > 0.55 AND NOT above[t-1] AND above
S_entry: h > 0.55 AND above[t-1] AND NOT above
X_L: h <= 0.55
X_S: h <= 0.55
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
| `SarAccelerationFactor` | `0.02m` |
| `SarMaxAccelerationFactor` | `0.2m` |
| `HurstPeriod` | `100` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `4` |

## Source

[C#](CS/ParabolicSarHurstStrategy.cs) | [Python](PY/parabolic_sar_hurst_strategy.py)
