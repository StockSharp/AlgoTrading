# Supertrend Distance Breakout

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy measures the distance above and below Supertrend separately. It trades a break beyond the usual range on that side and exits when the distance falls below its mean.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Indicators and the whole statistical window must be formed; entries require nonzero deviation. Statistics include the current sample and use population standard deviation.

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SuperTrend(SupertrendPeriod, SupertrendMultiplier)
x+ = max(D,0)
x− = max(-D,0)
μ+,σ+ = mean(x+,n), SD(x+,n)
μ−,σ− = mean(x−,n), SD(x−,n)

L: D > 0 ∧ x+ > μ+ + k × σ+
S: D < 0 ∧ x− > μ− + k × σ−
X_L: x+ < μ+
X_S: x− < μ−
```

n and k are the window and multiplier parameters below.

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

A 2% stop loss protects the position even while the distance remains above its mean. Local protection measures from the actual entry fill, monitors bid and ask, and closes the full position at market. The fill can differ from the trigger price.

## Default parameters

```text
SupertrendPeriod = 10
SupertrendMultiplier = 3
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## Source

[C#](CS/SupertrendDistanceBreakoutStrategy.cs) | [Python](PY/supertrend_distance_breakout_strategy.py)
