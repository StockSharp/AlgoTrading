# VWAP ADX Trend Strength

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
p = cumulative VWAP((H+L+C)/3,V)
a,+DI,-DI = ADX(AdxPeriod)

L_entry: a >= AdxThreshold AND +DI > -DI AND C > p
S_entry: a >= AdxThreshold AND +DI < -DI AND C < p
X_L: C <= p OR a < 0.8*AdxThreshold OR +DI < -DI
X_S: C >= p OR a < 0.8*AdxThreshold OR +DI > -DI
```

VWAP accumulates typical price × volume from startup, without a daily reset. Zero cumulative volume cannot produce a formed value.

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
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/VwapWithAdxTrendStrengthStrategy.cs) | [Python](PY/vwap_adx_trend_strength_strategy.py)
