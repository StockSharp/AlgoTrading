# Parabolic SAR Volatility Expansion

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
s = SAR(SarAf,SarMaxAf); a = ATR(AtrPeriod)
active = a >= SMA(a,AtrPeriod)+VolatilityExpansionFactor*SD(a,AtrPeriod)

L_entry: active AND C > s
S_entry: active AND C < s
X_L: C <= s OR NOT active
X_S: C >= s OR NOT active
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
| `SarAf` | `0.02m` |
| `SarMaxAf` | `0.2m` |
| `AtrPeriod` | `14` |
| `VolatilityExpansionFactor` | `2m` |
| `CooldownBars` | `84` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/ParabolicSarWithVolatilityExpansionStrategy.cs) | [Python](PY/parabolic_sar_volatility_expansion_strategy.py)
