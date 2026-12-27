# RSI Dynamic Overbought Oversold

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
r = RSI(RsiPeriod); p = SMA(C, MovingAvgPeriod)
mu = SMA(r, MovingAvgPeriod); sigma = SD(r, MovingAvgPeriod)
low = max(mu - StdDevMultiplier*sigma, 15); high = min(mu + StdDevMultiplier*sigma, 85)

L_entry: r <= low AND C >= 0.995*p
S_entry: r >= high AND C <= 1.005*p
X_L: r >= mu OR C < 0.995*p
X_S: r <= mu OR C > 1.005*p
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
| `RsiPeriod` | `14` |
| `MovingAvgPeriod` | `50` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `48` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/RsiDynamicOverboughtOversoldStrategy.cs) | [Python](PY/rsi_dynamic_overbought_oversold_strategy.py)
