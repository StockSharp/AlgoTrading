# Ichimoku Cloud Width Breakout

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trade an unusually wide Ichimoku cloud only when the close is outside it. A close above the cloud selects a long position and a close below it selects a short.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Indicators and the whole statistical window must be formed; entries require nonzero deviation. Statistics include the current sample and use population standard deviation.

```text
n = AvgPeriod
k = Multiplier
A,B = Ichimoku(TenkanPeriod, KijunPeriod, SenkouSpanBPeriod)
x = |A - B|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > max(A,B)
S: x > B+ ∧ C < min(A,B)
X_L: x ≤ μ
X_S: x ≤ μ
```

n and k are the window and multiplier parameters below.

A and B are the displaced Senkou values of the StockSharp Ichimoku indicator. Price between the cloud boundaries does not permit an entry.

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

Stop-loss distance is `StopLoss` percent. Take profit at 2%. Local protection measures from the actual entry fill, monitors bid and ask, and closes the full position at market. The fill can differ from the trigger price.

## Default parameters

```text
TenkanPeriod = 9
KijunPeriod = 26
SenkouSpanBPeriod = 52
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopLoss = 2.0
```

## Source

[C#](CS/IchimokuWidthBreakoutStrategy.cs) | [Python](PY/ichimoku_width_breakout_strategy.py)
