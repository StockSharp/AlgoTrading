# RSI Option Open Interest

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

A fresh spike in call open interest must coincide with RSI falling below 35 for a long entry. A put spike and RSI rising above 65 trigger a short.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
r=RSI(RsiPeriod); c,p=published CallOpenInterest,PutOpenInterest
call=c>SMA(c,OiPeriod)+OiDeviationFactor*SD(c,OiPeriod)
put=p>SMA(p,OiPeriod)+OiDeviationFactor*SD(p,OiPeriod)

L_entry: r[t-1] >= 35 AND r < 35 AND call AND NOT call[t-1]
S_entry: r[t-1] <= 65 AND r > 65 AND put AND NOT put[t-1]
X_L: r >= 52
X_S: r <= 48
```

Supply SignalHistoryFile with the CSV header below. PublishedAt is a UTC timestamp in .NET O format, including seven fractional digits and Z. The latest observation published at or before candle OpenTime is eligible only within SignalMaxAge. Sentiment must be in [-1,1], IV positive, OI and put/call ratios nonnegative. Invalid rows and duplicate security/publication pairs fail startup. Missing or stale data blocks entries and flattens an existing position; factors are never simulated from OHLC.

```csv
PublishedAt,SecurityId,CallOpenInterest,PutOpenInterest
```

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`CooldownBars`

Local protection measures from the actual entry fill, monitors bid and ask, and closes the full position at market. The fill can differ from the trigger price.

```text
SL = StopLoss %
TP = 2%
```

## Default parameters

| Parameter | Default |
|---|---|
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `OiPeriod` | `20` |
| `OiDeviationFactor` | `2m` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Source

[C#](CS/RsiWithOptionOpenInterestStrategy.cs) | [Python](PY/rsi_with_option_open_interest_strategy.py)
