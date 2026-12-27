# Supertrend Momentum Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
S = Supertrend(10,3); m = C[t]-C[t-MomentumPeriod]

L_entry: C > S AND m >= 0 AND m > m[t-1]
S_entry: C < S AND m <= 0 AND m < m[t-1]
X_L: C < S OR m < m[t-1]
X_S: C > S OR m > m[t-1]
```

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
| `SupertrendPeriod` | `10` |
| `SupertrendMultiplier` | `3m` |
| `MomentumPeriod` | `14` |
| `CooldownBars` | `84` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/SupertrendWithMomentumStrategy.cs) | [Python](PY/supertrend_momentum_filter_strategy.py)
