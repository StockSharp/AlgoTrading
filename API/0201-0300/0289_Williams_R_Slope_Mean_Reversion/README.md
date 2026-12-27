# Williams R Slope Mean Reversion

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades the return of Williams %R into its rolling deviation band; the formulas specify the direction and exits.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Indicators and the whole statistical window must be formed; entries require nonzero deviation. Statistics include the current sample and use population standard deviation.

```text
n = LookbackPeriod
k = DeviationMultiplier
I[t] = WilliamsR(WilliamsRPeriod)
x[t] = I[t] - I[t−1]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R− ∧ I ≤ LongWilliamsLevel
S: R+ ∧ I ≥ ShortWilliamsLevel
X_L: x ≥ μ
X_S: x ≤ μ
```

n and k are the window and multiplier parameters below. R− / R+ mean a return from below / above the previous band into the current band, rather than entry while still outside it.

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

A local native stop uses the actual filled entry price and the percentage parameter below. It monitors bid/ask and closes the full position with a market order; execution price can differ from the trigger. There is no take profit. `StopLossPercent`.

## Default parameters

```text
WilliamsRPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
LongWilliamsLevel = -80
ShortWilliamsLevel = -20
CandleType = 5 min
```

## Source

[C#](CS/WilliamsRSlopeMeanReversionStrategy.cs) | [Python](PY/williams_r_slope_mean_reversion_strategy.py)
