# VWAP Slope Mean Reversion

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades the return of VWAP into its rolling deviation band; the formulas specify the direction and exits.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Indicators and the whole statistical window must be formed; entries require nonzero deviation. Statistics include the current sample and use population standard deviation.

```text
n = SlopeLookback
k = ThresholdMultiplier
I[t] = Σ((H+L+C)/3 × V) / ΣV
x[t] = I[t] - I[t−1]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R−
S: R+
X_L: x ≥ μ
X_S: x ≤ μ
```

n and k are the window and multiplier parameters below. R− / R+ mean a return from below / above the previous band into the current band, rather than entry while still outside it.

VWAP accumulates typical price × volume from startup, without a daily reset. Zero cumulative volume cannot produce a formed value.

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

A local native stop uses the actual filled entry price and the percentage parameter below. It monitors bid/ask and closes the full position with a market order; execution price can differ from the trigger. There is no take profit. `StopLossPercent`.

## Default parameters

```text
SlopeLookback = 20
ThresholdMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
CandleType = 5 min
```

## Source

[C#](CS/VwapSlopeMeanReversionStrategy.cs) | [Python](PY/vwap_slope_mean_reversion_strategy.py)
