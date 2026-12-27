# Equivolume Bars Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The denominator contains the previous Lookback volumes and excludes the current candle. No entry is made with a zero denominator or a doji. An exit has priority; the same candle cannot close and reopen a position.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
V₋ = Σ(V[t−j], j=1..Lookback)
r = V[t] / V₋

L: r > VolumeThreshold ∧ C > O
S: r > VolumeThreshold ∧ C < O
X_L: r < VolumeThreshold ∨ C < O
X_S: r < VolumeThreshold ∨ C > O
```

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

```text
Lookback = 20
VolumeThreshold = 0.1
CandleType = 1 min
```

## Source

[C#](CS/EquivolumeBarsStrategy.cs) | [Python](PY/equivolume_bars_strategy.py)
