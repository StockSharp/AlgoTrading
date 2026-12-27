# Volatility Cluster Breakout

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

All moving statistics include the signal candle; ATR uses Wilder true-range smoothing. From flat, the high-volatility condition and a band breakout must both hold. Freeze the signal close and ATR for the stop, rather than moving it with later volatility. CooldownBars=60 blocks new entries after a signal order while every exit remains active; there is no take profit or trailing stop.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
M = SMA(C,PriceAvgPeriod)
σ = SD(C,PriceAvgPeriod)
A = ATR(AtrPeriod)
G = A ≥ 1.15 × SMA(A,2×AtrPeriod)
U = M + StdDevMultiplier × σ
D = M - StdDevMultiplier × σ
P_SL_long = C[t₀] - StopMultiplier × A[t₀]
P_SL_short = C[t₀] + StopMultiplier × A[t₀]

L: G ∧ A > 0 ∧ C ≥ U
S: G ∧ A > 0 ∧ C ≤ D
X_L: C ≤ M ∨ ¬G ∨ C ≤ P_SL_long
X_S: C ≥ M ∨ ¬G ∨ C ≥ P_SL_short
```

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

Exit levels are checked only at finished candle closes. They submit a market order for the entire actual position, so an intrabar touch alone does not trigger an exit and execution is not guaranteed at the level.

## Default parameters

```text
PriceAvgPeriod = 20
AtrPeriod = 14
StdDevMultiplier = 2
StopMultiplier = 2
CooldownBars = 60
CandleType = 5 min
```

## Source

[C#](CS/VolatilityClusterBreakoutStrategy.cs) | [Python](PY/volatility_cluster_breakout_strategy.py)
