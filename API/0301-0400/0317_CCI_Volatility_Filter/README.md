# CCI Volatility Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
r = CCI(CciPeriod); a = ATR(AtrPeriod); mu = SMA(a,AtrPeriod)
allowed = mu <= 0 OR a <= 10*mu

L_entry: allowed AND r <= CciOversold
S_entry: allowed AND r >= CciOverbought
X_L: native SL/TP
X_S: native SL/TP
```

New entries require a flat position. Signal exits take priority while a position is held. Orders adjust the actual filled position to +Volume, -Volume or zero with one market order; an unfinished order blocks another submission.

After a signal order, SignalCooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`SignalCooldownBars`

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = 1 %
TP = 2 %
```

## Default parameters

| Parameter | Default |
|---|---|
| `CciPeriod` | `20` |
| `AtrPeriod` | `14` |
| `CciOversold` | `-100m` |
| `CciOverbought` | `100m` |
| `SignalCooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/CciWithVolatilityFilterStrategy.cs) | [Python](PY/cci_with_volatility_filter_strategy.py)
