# Energy Advanced Policy Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The policy filter accepts manual NewsSentiment. Optional detection is a local price/volume heuristic: a large move with volume above the preceding BbLength-candle average replaces sentiment with its sign. It does not fetch news or identify an external policy event.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
F = EMA(C,FastLength)
Q = EMA(C,SlowLength)
R = RSI(C,RsiLength)
P = SMA(C,BbLength)
W = 200 × BbMult × SD(C,BbLength) / P
V₋ = mean(V[t−BbLength .. t−1])
Δ = 100 × (C[t]/C[t−1] - 1)
s = NewsSentiment
IsPolicyDetectionEnabled ∧ V > PolicyVolumeThreshold × V₋ ∧ |Δ| > PolicyPriceThreshold ⇒ s = sign(Δ)

L: F > Q ∧ R < RsiOverbought ∧ P > 0 ∧ W > BbSqueezePercent ∧ (¬IsNewsFilterEnabled ∨ s > 0)
S: —
X_L: R > RsiOverbought ∨ F ≤ Q
X_S: —
```

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

```text
FastLength = 21
SlowLength = 55
RsiLength = 14
RsiOverbought = 70
BbLength = 20
BbMult = 2
BbSqueezePercent = 1
NewsSentiment = 0
IsNewsFilterEnabled = false
IsPolicyDetectionEnabled = false
PolicyVolumeThreshold = 2
PolicyPriceThreshold = 1
CandleType = 1 min
```

## Source

[C#](CS/EnergyAdvancedPolicyStrategy.cs) | [Python](PY/energy_advanced_policy_strategy.py)
