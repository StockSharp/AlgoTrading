# Parabolic SAR Distance Breakout

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades statistical breakouts of Parabolic SAR; the formulas specify the direction and exits.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Indicators and the whole statistical window must be formed; entries require nonzero deviation. Statistics include the current sample and use population standard deviation.

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SAR(Acceleration, step=0.02, max=MaxAcceleration)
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

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

```text
Acceleration = 0.02
MaxAcceleration = 0.2
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## Source

[C#](CS/ParabolicSarDistanceBreakoutStrategy.cs) | [Python](PY/parabolic_sar_distance_breakout_strategy.py)
