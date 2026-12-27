# Supertrend Reversal Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Only a formed Supertrend side change triggers a signal. CooldownBars=500 blocks new entries for the next 500 finished candles after a signal order; the 15-minute default is preserved. During the pause, an opposite flip still flattens an existing position, but does not open the reverse leg. Outside cooldown it reaches the full opposite Volume.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
P = SuperTrend(Period,Multiplier)
u[t] = C[t] > P[t]

L: ¬u[t−1] ∧ u[t]
S: u[t−1] ∧ ¬u[t]
X_L: S ⇒ cooldown ? 0 : -Volume
X_S: L ⇒ cooldown ? 0 : +Volume
```

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

```text
Period = 10
Multiplier = 3.0
CandleType = 15 min
CooldownBars = 500
```

## Source

[C#](CS/SupertrendReversalStrategy.cs) | [Python](PY/supertrend_reversal_strategy.py)
