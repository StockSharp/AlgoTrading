# Z-Score Volume Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The entry comes on a return inside the price band with elevated volume. A return from below opens a long position, a return from above opens a short.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Indicators and the whole statistical window must be formed; entries require nonzero deviation. Statistics include the current sample and use population standard deviation.

```text
n = LookbackPeriod
k = ZScoreThreshold
x = C
z = (C - μ) / σ
F = V ≥ VolumeFactor × SMA(V, LookbackPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R− ∧ F
S: R+ ∧ F
X_L: z ≥ -ExitThreshold
X_S: z ≤ ExitThreshold
```

n and k are the window and multiplier parameters below. R− / R+ mean a return from below / above the previous band into the current band, rather than entry while still outside it.

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

The stop loss and take profit are equally far from the fill. `StopLossPercent` controls both distances and defaults to 2%. Local protection measures from the actual entry fill, monitors bid and ask, and closes the full position at market. The fill can differ from the trigger price.

## Default parameters

```text
LookbackPeriod = 20
ZScoreThreshold = 2.0
ExitThreshold = 0.3
VolumeFactor = 1.2
StopLossPercent = 2
CooldownBars = 100
CandleType = 5 min
```

## Source

[C#](CS/ZScoreVolumeFilterStrategy.cs) | [Python](PY/zscore_volume_filter_strategy.py)
