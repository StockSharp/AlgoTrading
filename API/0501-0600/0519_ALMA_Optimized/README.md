# ALMA Optimized Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy blends an Arnaud Legoux Moving Average with a long-term EMA, ADX, RSI, and Bollinger Bands. An ATR based filter ensures sufficient volatility. Positions use ATR multiples for stop-loss and take-profit, with an optional time-based exit.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
volatility := ATR(AtrLength)/C>MinimumAtr
ALMA := Gaussian_weighted_average(oldest_to_newest,AlmaLength,offset=0.65,sigma=6)
L := volatility && C>EMA(EmaLength) && C>ALMA && RSI>30 && ADX>AdxLevel && C<BB.upper
S := volatility && cross_down(C,EMA(FastEmaLength))
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
ExitBars>0 && holding_bars>=ExitBars => target=0
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

ALMA weights run from the oldest to the newest price. MinimumAtr is ATR/price: 0.005 means 0.5%.

## Default parameters

| Parameter | Default |
|---|---|
| AlmaLength | 9 |
| EmaLength | 72 |
| CooldownBars | 7 |
| CandleType | 5 min |
| FastEmaLength | 20 |
| AtrLength | 14 |
| AdxLength | 10 |
| RsiLength | 14 |
| BbLength | 20 |
| BbMultiplier | 3 |
| MinimumAtr | 0.005 |
| AdxLevel | 30 |
| StopAtrMultiplier | 5 |
| TakeAtrMultiplier | 4 |
| ExitBars | 0 |

## Source

- [C#](CS/AlmaOptimizedStrategy.cs)
- [Python](PY/alma_optimized_strategy.py)
