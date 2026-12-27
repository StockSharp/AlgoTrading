# Stochastic Implied Volatility Skew

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy compares put IV minus call IV with its moving average. It buys with a high spread and low stochastic K, and sells short with the opposite combination.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
Kraw=100*(C-lowest(L,StochLength))/(highest(H,StochLength)-lowest(L,StochLength))
K=SMA(Kraw,StochK); D=SMA(K,StochD)
skew=published PutIv-published CallIv; mean=SMA(skew,IvPeriod)

L_entry: K < 25 AND skew > mean
S_entry: K > 75 AND skew < mean
X_L: K >= 50
X_S: K <= 50
```

Both K and D smoothing windows must form before trading.

Supply SignalHistoryFile with the CSV header below. PublishedAt is a UTC timestamp in .NET O format, including seven fractional digits and Z. The latest observation published at or before candle OpenTime is eligible only within SignalMaxAge. Sentiment must be in [-1,1], IV positive, OI and put/call ratios nonnegative. Invalid rows and duplicate security/publication pairs fail startup. Missing or stale data blocks entries and flattens an existing position; factors are never simulated from OHLC.

```csv
PublishedAt,SecurityId,CallIv,PutIv
```

New entries require a flat position. Signal exits take priority while a position is held. Orders adjust the actual filled position to +Volume, -Volume or zero with one market order; an unfinished order blocks another submission.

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
| `StochLength` | `14` |
| `StochK` | `3` |
| `StochD` | `3` |
| `IvPeriod` | `20` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Source

[C#](CS/StochasticImpliedVolatilitySkewStrategy.cs) | [Python](PY/stochastic_implied_volatility_skew_strategy.py)
