# Correlation Mean Reversion

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Requires two distinct securities on the same candle frame. Only finished observations with equal OpenTime enter Pearson correlation of closing price levels; unmatched older bars are discarded after both streams pass them. Divergence compares one-step relative returns of consecutive matched pairs. Only the primary instrument is traded; this is not a two-leg hedge. The secondary stream is a required input, not an automatically downloaded external index. Statistics use the full current rolling window and population deviation.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
a[t],b[t]: equal OpenTime
q = Pearson(a,b,CorrelationPeriod)
μ = mean(q,LookbackPeriod)
σ = SD(q,LookbackPeriod)
z = σ > 0 ? (q-μ)/σ : 0
D = a[t]/a[t−1] - b[t]/b[t−1]
R = z[t−1] < -DeviationThreshold ∧ z[t] ≥ -DeviationThreshold

L: R ∧ D ≤ -DivergenceThreshold
S: R ∧ D ≥ DivergenceThreshold
X_L: z ≥ -ExitThreshold ∨ D ≥ -DivergenceThreshold/2
X_S: z ≥ -ExitThreshold ∨ D ≤ DivergenceThreshold/2
```

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

A local native stop uses the actual filled entry price and the percentage parameter below. It monitors bid/ask and closes the full position with a market order; execution price can differ from the trigger. There is no take profit. `StopLossPercent`.

## Default parameters

```text
Security2Id = Paths.HistoryDefaultSecurity2
CorrelationPeriod = 20
LookbackPeriod = 20
DeviationThreshold = 2
ExitThreshold = 0.15
DivergenceThreshold = 0.003
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## Source

[C#](CS/CorrelationMeanReversionStrategy.cs) | [Python](PY/correlation_mean_reversion_strategy.py)
