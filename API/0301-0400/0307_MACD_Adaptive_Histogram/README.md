# MACD Adaptive Histogram

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
h = MACD(FastPeriod, SlowPeriod) - EMA(MACD, SignalPeriod)
mu = SMA(h, HistogramAvgPeriod); sigma = SD(h, HistogramAvgPeriod)

L_entry: sigma > 0 AND h > 0 AND h >= mu + StdDevMultiplier*sigma
S_entry: sigma > 0 AND h < 0 AND h <= mu - StdDevMultiplier*sigma
X_L: h <= mu
X_S: h >= mu
```

New entries require a flat position. Signal exits take priority while a position is held. Orders adjust the actual filled position to +Volume, -Volume or zero with one market order; an unfinished order blocks another submission.

After a signal order, the cooldown blocks both entries and signal exits for the configured number of subsequent formed samples. Native protection remains active.

`CooldownBars`

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = StopLossPercent %
```

## Default parameters

| Parameter | Default |
|---|---|
| `FastPeriod` | `12` |
| `SlowPeriod` | `26` |
| `SignalPeriod` | `9` |
| `HistogramAvgPeriod` | `20` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `16` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Source

[C#](CS/MacdAdaptiveHistogramStrategy.cs) | [Python](PY/macd_adaptive_histogram_strategy.py)
