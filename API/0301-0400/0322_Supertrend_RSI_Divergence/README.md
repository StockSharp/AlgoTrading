# Supertrend RSI Divergence

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
s = Supertrend(SupertrendPeriod,SupertrendMultiplier); r = RSI(RsiPeriod)
div = divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C > s AND r < 60
S_entry: div < 0 AND C < s AND r > 40
X_L: C < s OR r >= 60
X_S: C > s OR r <= 40
```

Divergence compares two preceding disjoint windows of DivergenceLookback candles, excluding the current candle. A lower price low with a higher oscillator value at that low is bullish; a higher price high with a lower oscillator value at that high is bearish. Ties use the earlier extreme; bullish divergence has priority.

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = 1 %
TP = 2 %
```

## Default parameters

| Parameter | Default |
|---|---|
| `SupertrendPeriod` | `10` |
| `SupertrendMultiplier` | `3.0m` |
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Source

[C#](CS/SupertrendRsiDivergenceStrategy.cs) | [Python](PY/supertrend_rsi_divergence_strategy.py)
