# Keltner RSI Divergence

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
p = EMA(C,EmaPeriod); a = ATR(AtrPeriod); r = RSI(RsiPeriod)
div = divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C <= p-AtrMultiplier*a+0.1*a
S_entry: div < 0 AND C >= p+AtrMultiplier*a-0.1*a
X_L: C >= p OR r >= 50
X_S: C <= p OR r <= 50
```

Divergence compares two preceding disjoint windows of DivergenceLookback candles, excluding the current candle. A lower price low with a higher oscillator value at that low is bullish; a higher price high with a lower oscillator value at that high is bearish. Ties use the earlier extreme; bullish divergence has priority.

New entries require a flat position. Signal exits take priority while a position is held. Orders adjust the actual filled position to +Volume, -Volume or zero with one market order; an unfinished order blocks another submission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`CooldownBars`

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = StopLossPercent %
```

## Default parameters

| Parameter | Default |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2m` |
| `RsiPeriod` | `14` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Source

[C#](CS/KeltnerWithRsiDivergenceStrategy.cs) | [Python](PY/keltner_rsi_divergence_strategy.py)
