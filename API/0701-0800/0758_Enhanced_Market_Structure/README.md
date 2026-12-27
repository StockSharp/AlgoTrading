# Enhanced Market Structure Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Swing extremes exclude the current candle. A sweep breaks a previous extreme intrabar and closes back beyond it. EMA direction, RSI around 50, MACD histogram sign, volume above its average and the minimum ATR-relative range must all agree.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
P_H = max(H[t−SwingLength .. t−1])
P_L = min(L[t−SwingLength .. t−1])
F = EMA(C,FastEmaPeriod)
Q = EMA(C,SlowEmaPeriod)
R = RSI(C,RsiPeriod)
M = MACD(MacdFast,MacdSlow) - Signal(MacdSignal)
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ H-L ≥ MinimumAtrRatio × A

L: G ∧ (C > P_H ∨ (L < P_L ∧ C > P_L)) ∧ F > Q ∧ R > 50 ∧ M > 0
S: G ∧ (C < P_L ∨ (H > P_H ∧ C < P_H)) ∧ F < Q ∧ R < 50 ∧ M < 0
X_L: S ⇒ -Volume
X_S: L ⇒ +Volume
```

An opposite signal targets the full opposite Volume from the actual position; reversing +Volume to -Volume submits 2 × Volume. Same-direction signals do not add exposure.

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

```text
SwingLength = 10
AtrPeriod = 14
RsiPeriod = 14
FastEmaPeriod = 12
SlowEmaPeriod = 26
MacdFast = 12
MacdSlow = 26
MacdSignal = 9
VolumePeriod = 20
MinimumAtrRatio = 0.5
CandleType = 1 h
```

## Source

[C#](CS/EnhancedMarketStructureStrategy.cs) | [Python](PY/enhanced_market_structure_strategy.py)
