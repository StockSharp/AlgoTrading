# Enhanced Range Filter Strategy with ATR TP/SL

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The adaptive filter is initialized from the close after both range EMAs form. Entry requires crossing the filter together with every volume, RSI, EMA and ATR filter. Freeze the signal ATR distances; stop and take-profit levels are then based on the actual average fill. These are candle-close checks, not native intrabar stop orders.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
d[t] = |C[t]-C[t−1]|
r[t] = RangeMultiplier × EMA(EMA(d,RangePeriod),2×RangePeriod−1)
f[t] = C[t] > f[t−1] ? max(f[t−1],C[t]-r[t]) : min(f[t−1],C[t]+r[t])
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ RsiLower ≤ RSI(C,RsiPeriod) ≤ RsiUpper ∧ A > MinimumAtrRatio × SMA(A,AtrAveragePeriod)
D_SL = StopLossMultiplier × A[t₀]
D_TP = TakeProfitMultiplier × A[t₀]

L: G ∧ C[t−1] ≤ f[t−1] ∧ C[t] > f[t] ∧ EMA(C,FastEmaPeriod) > EMA(C,SlowEmaPeriod)
S: G ∧ C[t−1] ≥ f[t−1] ∧ C[t] < f[t] ∧ EMA(C,FastEmaPeriod) < EMA(C,SlowEmaPeriod)
X_L: C ≤ E - D_SL ∨ C ≥ E + D_TP
X_S: C ≥ E + D_SL ∨ C ≤ E - D_TP
```

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

Exit levels are checked only at finished candle closes. They submit a market order for the entire actual position, so an intrabar touch alone does not trigger an exit and execution is not guaranteed at the level.

## Default parameters

```text
RangePeriod = 20
RangeMultiplier = 2
AtrPeriod = 14
RsiPeriod = 14
RsiLower = 40
RsiUpper = 60
FastEmaPeriod = 9
SlowEmaPeriod = 21
VolumePeriod = 20
AtrAveragePeriod = 20
MinimumAtrRatio = 1
TakeProfitMultiplier = 3
StopLossMultiplier = 1.5
CandleType = 1 min
```

## Source

[C#](CS/EnhancedRangeFilterAtrTpSlStrategy.cs) | [Python](PY/enhanced_range_filter_atr_tp_sl_strategy.py)
