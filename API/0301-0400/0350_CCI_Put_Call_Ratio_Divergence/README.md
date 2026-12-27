# CCI Put Call Ratio Divergence

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
c=CCI(CciPeriod); p=published PutCallRatio
distance=AtrMultiplier*ATR(14)[entry]

L_entry: C < C[t-1] AND p > p[t-1] AND c[t-1] >= -100 AND c < -100
S_entry: C > C[t-1] AND p < p[t-1] AND c[t-1] <= 100 AND c > 100
X_L: c >= 20 OR C <= E-distance
X_S: c <= -20 OR C >= E+distance
```

Supply SignalHistoryFile with the CSV header below. PublishedAt is a UTC timestamp in .NET O format, including seven fractional digits and Z. The latest observation published at or before candle OpenTime is eligible only within SignalMaxAge. Sentiment must be in [-1,1], IV positive, OI and put/call ratios nonnegative. Invalid rows and duplicate security/publication pairs fail startup. Missing or stale data blocks entries and flattens an existing position; factors are never simulated from OHLC.

```csv
PublishedAt,SecurityId,PutCallRatio
```

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`CooldownBars`

The ATR distance is frozen at the entry signal. The stop is measured from the actual average fill, checked at finished candle closes and closed at market; it does not trail. There is no take profit.

## Default parameters

| Parameter | Default |
|---|---|
| `CciPeriod` | `20` |
| `AtrMultiplier` | `2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Source

[C#](CS/CciPutCallRatioDivergenceStrategy.cs) | [Python](PY/cci_put_call_ratio_divergence_strategy.py)
