# VWAP Stochastic Divergence

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
p=cumulative VWAP((H+L+C)/3,V); a=ADX(AdxPeriod)
Kraw=100*(C-lowest(L,StochPeriod))/(highest(H,StochPeriod)-lowest(L,StochPeriod))
K=SMA(Kraw,KPeriod); D=SMA(K,DPeriod)
div=divergence(H,L,K,DivergenceLookback)

L_entry: a >= AdxThreshold AND div > 0 AND C < p
S_entry: a >= AdxThreshold AND div < 0 AND C > p
X_L: C >= p OR a < AdxExitThreshold OR K >= 80
X_S: C <= p OR a < AdxExitThreshold OR K <= 20
```

Divergence compares two preceding disjoint windows of DivergenceLookback candles, excluding the current candle. A lower price low with a higher oscillator value at that low is bullish; a higher price high with a lower oscillator value at that high is bearish. Ties use the earlier extreme; bullish divergence has priority.

VWAP accumulates typical price × volume from startup, without a daily reset. Zero cumulative volume cannot produce a formed value.

Both K and D smoothing windows must form before trading.

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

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
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `AdxExitThreshold` | `20m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `4` |
| `StochPeriod` | `14` |
| `KPeriod` | `3` |
| `DPeriod` | `3` |
| `DivergenceLookback` | `5` |

## Source

[C#](CS/VwapAdxTrendStrategy.cs) | [Python](PY/vwap_adx_trend_strategy.py)
