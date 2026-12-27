# MACD Sentiment Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

A MACD histogram zero crossing opens a position only if the latest published sentiment exceeds the threshold in the same direction.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
h=MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
s=published Sentiment

L_entry: h[t-1] <= 0 AND h > 0 AND s > Threshold
S_entry: h[t-1] >= 0 AND h < 0 AND s < -Threshold
X_L: h <= 0 OR s < 0
X_S: h >= 0 OR s > 0
```

Supply SignalHistoryFile with the CSV header below. PublishedAt is a UTC timestamp in .NET O format, including seven fractional digits and Z. The latest observation published at or before candle OpenTime is eligible only within SignalMaxAge. Sentiment must be in [-1,1], IV positive, OI and put/call ratios nonnegative. Invalid rows and duplicate security/publication pairs fail startup. Missing or stale data blocks entries and flattens an existing position; factors are never simulated from OHLC.

```csv
PublishedAt,SecurityId,Sentiment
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
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `Threshold` | `0.5m` |
| `CooldownBars` | `24` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Source

[C#](CS/MacdWithSentimentFilterStrategy.cs) | [Python](PY/macd_with_sentiment_filter_strategy.py)
