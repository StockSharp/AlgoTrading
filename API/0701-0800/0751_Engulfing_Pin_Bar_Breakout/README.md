# Engulfing & Pin Bar Breakout Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The immediately preceding candle is the signal; only the next finished close can confirm its high/low breakout. A pin bar has nonzero body, one wick at least twice the body and the other no longer than the body. Engulfing uses the bodies of two opposite candles, including equal boundaries. The stop stays at the opposite signal extreme; take profit uses actual average entry risk: 5R long and 4R short by default.

RiskPercent is a cash fraction: 0.02 means 2%. Size uses current Portfolio.CurrentValue and the confirmation-close distance to the signal stop, is capped by Volume and rounded down to VolumeStep. There is no order if the resulting size is zero; a gap at execution can change the realized risk.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
b = |C - O| > 0
w− = min(C,O) - L
w+ = H - max(C,O)
Pin+ = w− ≥ 2b ∧ w+ ≤ b
Pin− = w+ ≥ 2b ∧ w− ≤ b
Engulf+ = C[t−1] < O[t−1] ∧ C > O ∧ O ≤ C[t−1] ∧ C ≥ O[t−1]
Engulf− = C[t−1] > O[t−1] ∧ C < O ∧ O ≥ C[t−1] ∧ C ≤ O[t−1]
D = |E - P_stop|
Q = floor(min(Volume, Cash × RiskPercent / |C - P_stop|) / VolumeStep) × VolumeStep

L: (Pin+ ∨ Engulf+)[t−1] ∧ C[t] > H[t−1]
S: (Pin− ∨ Engulf−)[t−1] ∧ C[t] < L[t−1]
X_L: C ≤ L_signal ∨ C ≥ E + LongProfitRatio × D
X_S: C ≥ H_signal ∨ C ≤ E - ShortProfitRatio × D
```

Exit levels are checked only at finished candle closes. They submit a market order for the entire actual position, so an intrabar touch alone does not trigger an exit and execution is not guaranteed at the level.

## Default parameters

```text
LongProfitRatio = 5
ShortProfitRatio = 4
RiskPercent = 0.02
CandleType = 1 min
```

## Source

[C#](CS/EngulfingPinBarBreakoutStrategy.cs) | [Python](PY/engulfing_pin_bar_breakout_strategy.py)
