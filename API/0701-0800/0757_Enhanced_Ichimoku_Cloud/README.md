# Enhanced Ichimoku Cloud Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The date window is inclusive and must use UTC. Tenkan/Kijun use current windows; cloud spans use windows ending Displacement bars earlier, and the breakout compares one high BreakoutLookback bars ago. The daily defaults require 252 candles before trading. The bundled one-month archive cannot form that default; dedicated tests use an explicitly shorter profile and check unchanged defaults separately. Only long positions are opened.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
mid(n,t) = (max(H[t−n+1..t]) + min(L[t−n+1..t])) / 2
T = mid(ConversionPeriods,t)
K = mid(BasePeriods,t)
A = (mid(ConversionPeriods,t−Displacement) + mid(BasePeriods,t−Displacement)) / 2
B = mid(LaggingSpan2Periods,t−Displacement)
F = EMA(C,EmaPeriod)
active = StartDate ≤ OpenTime ≤ EndDate

L: active ∧ T > K ∧ A > B ∧ C > H[t−BreakoutLookback] ∧ C > F
S: —
X_L: ¬active ∨ T < K
X_S: —
```

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

```text
ConversionPeriods = 7
BasePeriods = 211
LaggingSpan2Periods = 120
Displacement = 41
EmaPeriod = 171
BreakoutLookback = 25
StartDate = 2018-01-01 UTC
EndDate = 2069-12-31 UTC
CandleType = 1 d
```

## Source

[C#](CS/EnhancedIchimokuCloudStrategy.cs) | [Python](PY/enhanced_ichimoku_cloud_strategy.py)
