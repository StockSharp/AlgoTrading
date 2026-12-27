# BB Breakout Momentum Squeeze Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The BB Breakout Momentum Squeeze strategy combines a Bollinger Breakout oscillator with a volatility squeeze filter. The squeeze is detected when Bollinger Bands move outside Keltner Channels, signaling potential expansion. A long trade occurs when the bullish breakout oscillator crosses above the threshold during this expansion, while a short trade uses the bearish crossing. Stops are based on an ATR band and a risk‑reward target completes the exit logic.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
bull := 100*SMA(max(C-BB.upper,0))/SMA(abs(C-BB.upper))
bear := 100*SMA(max(BB.lower-C,0))/SMA(abs(BB.lower-C))
squeeze_off := squeeze_BB.upper>KC.upper || squeeze_BB.lower<KC.lower
KC := EMA(C,SqueezeLength) +/- ATR(SqueezeLength)*KcMultiplier
L/S := position=0 && squeeze_off && cross_up(bull/bear,Threshold)
long_stop := SMA(C-ATR*AtrMultiplier,3)[entry]
short_stop := SMA(C+ATR*AtrMultiplier,3)[entry]
take := E +/- abs(E-stop)*RrRatio
stop_or_take => target=0
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 5 min |
| BbLength | 14 |
| BbMultiplier | 1.0 |
| Threshold | 50 |
| SqueezeLength | 20 |
| SqueezeBbMultiplier | 2.0 |
| KcMultiplier | 2.0 |
| AtrLength | 30 |
| AtrMultiplier | 1.4 |
| RrRatio | 1.5 |

## Source

- [C#](CS/BbBreakoutMomentumSqueezeStrategy.cs)
- [Python](PY/bb_breakout_momentum_squeeze_strategy.py)
