# Seasonality Adjusted Momentum

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

SeasonalityHistoryFile is required: UTF-8 CSV with header SecurityId,Month,Open,Close. Month uses yyyy-MM; numbers use a decimal point and prices must be positive. Duplicate months for the selected instrument and malformed rows prevent startup; other security IDs are ignored. S averages same-calendar-month returns from prior years within SeasonalityLookbackYears=10, requiring MinimumSeasonalSamples=2. Current-year and future observations are excluded. The threshold 0.5 is in percentage points. Momentum must form before its SMA starts; insufficient seasonal history forbids new entries. Every signal decision, including signal exits, observes the 120-bar cooldown after a signal order; the separate local native 2% stop stays active. Supply actual monthly observations, not a fixed seasonal score table.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
M[t] = C[t] - C[t−MomentumPeriod]
A = SMA(M,MomentumPeriod)
S = mean(100 × (Close_month/Open_month - 1))
G_L = S ≥ SeasonalityThreshold
G_S = S ≤ -SeasonalityThreshold

L: G_L ∧ M > A
S: G_S ∧ M < A
X_L: ¬G_L ∨ M < A
X_S: ¬G_S ∨ M > A
```

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

A local native stop uses the actual filled entry price and the percentage parameter below. It monitors bid/ask and closes the full position with a market order; execution price can differ from the trigger. There is no take profit. `StopLossPercent`.

## Default parameters

```text
SeasonalityHistoryFile = required UTF-8 CSV
MinimumSeasonalSamples = 2
SeasonalityLookbackYears = 10
MomentumPeriod = 14
SeasonalityThreshold = 0.5
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## Source

[C#](CS/SeasonalityAdjustedMomentumStrategy.cs) | [Python](PY/seasonality_adjusted_momentum_strategy.py)
