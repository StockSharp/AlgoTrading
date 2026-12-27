# Bollinger Volatility Breakout

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
B = Bollinger(C, BollingerPeriod, BollingerDeviation)
a = ATR(AtrPeriod); mu = SMA(a, AtrPeriod); sigma = SD(a, AtrPeriod)
active = a >= mu + AtrDeviationMultiplier*sigma; E0 = C at entry signal
stop = E0 - side*StopLossMultiplier*a[entry signal]

L_entry: active AND a > 0 AND C >= B.upper
S_entry: active AND a > 0 AND C <= B.lower
X_L: C <= B.middle OR NOT active OR C <= stop
X_S: C >= B.middle OR NOT active OR C >= stop
```

New entries require a flat position. Signal exits take priority while a position is held. Orders adjust the actual filled position to +Volume, -Volume or zero with one market order; an unfinished order blocks another submission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`CooldownBars`

The stop distance is frozen from the entry signal's ATR and measured from that signal's close E0, using StopLossMultiplier. It is checked at finished closes and exits at market; there is no take profit.

## Default parameters

| Parameter | Default |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerDeviation` | `2m` |
| `AtrPeriod` | `14` |
| `AtrDeviationMultiplier` | `2m` |
| `StopLossMultiplier` | `2m` |
| `CooldownBars` | `84` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/BollingerVolatilityBreakoutStrategy.cs) | [Python](PY/bollinger_volatility_breakout_strategy.py)
