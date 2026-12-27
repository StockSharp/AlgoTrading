# Parabolic SAR Sentiment Divergence

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
s=SAR(StartAf,MaxAf); div=divergence(H,L,published Sentiment,DivergenceLookback)
best=max(closed C since fill) for long; min(closed C since fill) for short

L_entry: div > 0 AND C > s
S_entry: div < 0 AND C < s
X_L: C < s OR C <= 0.98*best OR C >= 1.02*E
X_S: C > s OR C >= 1.02*best OR C <= 0.98*E
```

Divergence compares two preceding disjoint windows of DivergenceLookback candles, excluding the current candle. A lower price low with a higher oscillator value at that low is bullish; a higher price high with a lower oscillator value at that high is bearish. Ties use the earlier extreme; bullish divergence has priority.

Supply SignalHistoryFile with the CSV header below. PublishedAt is a UTC timestamp in .NET O format, including seven fractional digits and Z. The latest observation published at or before candle OpenTime is eligible only within SignalMaxAge. Sentiment must be in [-1,1], IV positive, OI and put/call ratios nonnegative. Invalid rows and duplicate security/publication pairs fail startup. Missing or stale data blocks entries and flattens an existing position; factors are never simulated from OHLC.

```csv
PublishedAt,SecurityId,Sentiment
```

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`CooldownBars`

The 2% trailing stop and 2% take profit are checked at finished candle closes and executed at market. The trailing reference starts at the actual fill and advances only with favorable closed prices. There is no intrabar native protective order.

## Default parameters

| Parameter | Default |
|---|---|
| `StartAf` | `0.02m` |
| `MaxAf` | `0.2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |
| `DivergenceLookback` | `5` |

## Source

[C#](CS/ParabolicSarSentimentDivergenceStrategy.cs) | [Python](PY/parabolic_sar_sentiment_divergence_strategy.py)
