# Donchian Volatility Contraction

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
U,D = highest(H,DonchianPeriod), lowest(L,DonchianPeriod)
w = U-D; mu = SMA(w,DonchianPeriod); sigma = SD(w,DonchianPeriod)
squeeze = w[t-1] <= max(mu[t-1]-VolatilityFactor*sigma[t-1],PriceStep)
a = ATR(AtrPeriod); mid = (U[t-1]+D[t-1])/2

L_entry: squeeze AND C >= U[t-1]+0.05*a
S_entry: squeeze AND C <= D[t-1]-0.05*a
X_L: C <= mid
X_S: C >= mid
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
| `DonchianPeriod` | `20` |
| `AtrPeriod` | `14` |
| `VolatilityFactor` | `2m` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/DonchianWithVolatilityContractionStrategy.cs) | [Python](PY/donchian_volatility_contraction_strategy.py)
