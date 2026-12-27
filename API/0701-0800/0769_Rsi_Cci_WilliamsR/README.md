# RSI CCI Williams %R

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

All three oscillator thresholds must agree on the same finished candle. Entries are made only from flat. Native local take profit and stop loss protect actual fills on bid/ask with market exits; defaults are 2% profit and 1% loss, with 45-minute candles. Signal opposite conditions do not themselves reverse an open position.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

```text
R = RSI(C,RsiPeriod)
K = CCI(CciPeriod)
W = WilliamsR(WilliamsRPeriod)

L: R < RsiOversold ∧ K < CciOversold ∧ W < WilliamsOversold
S: R > RsiOverbought ∧ K > CciOverbought ∧ W > WilliamsOverbought
X_L: bid ≤ E×(1-StopLossPercent/100) ∨ bid ≥ E×(1+TakeProfitPercent/100)
X_S: ask ≥ E×(1+StopLossPercent/100) ∨ ask ≤ E×(1-TakeProfitPercent/100)
```

Entries require a flat position and trading permission. Each market order targets +Volume, -Volume or zero from the actual filled position; a pending order prevents another submission.

## Default parameters

```text
RsiPeriod = 14
CciPeriod = 20
WilliamsRPeriod = 14
RsiOversold = 30
RsiOverbought = 70
CciOversold = -100
CciOverbought = 100
WilliamsOversold = -80
WilliamsOverbought = -20
TakeProfitPercent = 2
StopLossPercent = 1
CandleType = 45 min
```

## Source

[C#](CS/RsiCciWilliamsRStrategy.cs) | [Python](PY/rsi_cci_williams_r_strategy.py)
