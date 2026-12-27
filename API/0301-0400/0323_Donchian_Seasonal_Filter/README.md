# Donchian Seasonal Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
U,D = highest(H,DonchianPeriod), lowest(L,DonchianPeriod)
r[y,m] = 100*(Close[y,m]/Open[y,m]-1)
season = mean(r[y,m]) for currentYear-SeasonalDataCount <= y < currentYear
ready = count(r[y,m]) >= MinimumSeasonalSamples; mid=(U[t-1]+D[t-1])/2

L_entry: ready AND season > SeasonalThreshold AND C > U[t-1]
S_entry: ready AND season < -SeasonalThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

SeasonalityHistoryFile must contain the CSV header SecurityId,Month,Open,Close, where Month is yyyy-MM. Prices must be positive and each security/month unique. Only the same calendar month in prior years inside SeasonalDataCount is averaged; the current and future year are excluded. MinimumSeasonalSamples defaults to two. No built-in monthly score table is used.

New entries require a flat position. Signal exits take priority while a position is held. Orders adjust the actual filled position to +Volume, -Volume or zero with one market order; an unfinished order blocks another submission.

After a signal order, SignalCooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`SignalCooldownBars`

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = 2 %
TP = 2 %
```

## Default parameters

| Parameter | Default |
|---|---|
| `DonchianPeriod` | `20` |
| `SeasonalThreshold` | `0.5m` |
| `SeasonalDataCount` | `5` |
| `SignalCooldownBars` | `12` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SeasonalityHistoryFile` | `(string)null` |
| `MinimumSeasonalSamples` | `2` |

## Source

[C#](CS/DonchianSeasonalStrategy.cs) | [Python](PY/donchian_seasonal_filter_strategy.py)
