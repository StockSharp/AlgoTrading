# Volatility Adjusted Momentum

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Dividing momentum by ATR measures the move in units of recent volatility. A breakout opens a position in the direction of the move.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Indicators and the whole statistical window must be formed; entries require nonzero deviation. Statistics include the current sample and use population standard deviation.

```text
n = LookbackPeriod
k = DeviationMultiplier
x[t] = (C[t] - C[t−MomentumPeriod]) / ATR(AtrPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > 0 ∧ x > B+
S: x < 0 ∧ x < B−
X_L: x ≤ μ
X_S: x ≥ μ
```

n and k are the window and multiplier parameters below.

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

The trailing stop follows the highest price since a long entry or the lowest since a short entry. `StopLoss` defaults to 2 price units. It can also be set as a percentage. A breach closes the entire position at market.

## Default parameters

```text
MomentumPeriod = 14
AtrPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLoss = new Unit(2, UnitTypes.Absolute)
CandleType = 5 min
```

## Source

[C#](CS/VolatilityAdjustedMomentumStrategy.cs) | [Python](PY/volatility_adjusted_momentum_strategy.py)
