# Parabolic SAR Distance Mean Reversion

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades the return of Parabolic SAR into its rolling deviation band; the formulas specify the direction and exits.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Indicators and the whole statistical window must be formed; entries require nonzero deviation. Statistics include the current sample and use population standard deviation.

```text
n = LookbackPeriod
k = DeviationMultiplier
P = SAR(AccelerationFactor, step=AccelerationFactor, max=AccelerationLimit)
x = |C - P|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R+ ∧ C < P
S: R+ ∧ C > P
X_L: x ≤ μ ∨ C > P
X_S: x ≤ μ ∨ C < P
```

n and k are the window and multiplier parameters below. R− / R+ mean a return from below / above the previous band into the current band, rather than entry while still outside it.

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

A local native stop uses the actual filled entry price and the percentage parameter below. It monitors bid/ask and closes the full position with a market order; execution price can differ from the trigger. There is no take profit. `StopLossPercent`.

## Default parameters

```text
AccelerationFactor = 0.02
AccelerationLimit = 0.2
LookbackPeriod = 20
DeviationMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
CandleType = 5 min
```

## Source

[C#](CS/ParabolicSarDistanceMeanReversionStrategy.cs) | [Python](PY/parabolic_sar_distance_mean_reversion_strategy.py)
