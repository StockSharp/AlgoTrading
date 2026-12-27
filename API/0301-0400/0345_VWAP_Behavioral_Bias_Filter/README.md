# VWAP Behavioral Bias Filter

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
p=cumulative VWAP((H+L+C)/3,V); r=100*(C/O-1) over BiasWindowSize
m=sum(last 5 r); v=SD(r); n=max same-sign run length minus 1
b=abs(C-O)/(H-L), or 0 if H=L
score=clamp(clamp(m/2,-.5,.5)+sign(m)*min(.3,v/10)
 +sign(m)*min(.2,n/10)+(1 if C>O else -1)*b*.2,-1,1)

L_entry: C < p AND score < -BiasThreshold
S_entry: C > p AND score > BiasThreshold
X_L: C > p
X_S: C < p
```

The bias score is an explicit price/candle heuristic. It is not observed investor sentiment, news sentiment or a psychological measurement.

VWAP accumulates typical price × volume from startup, without a daily reset. Zero cumulative volume cannot produce a formed value.

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = StopLoss %
```

## Default parameters

| Parameter | Default |
|---|---|
| `BiasThreshold` | `0.5m` |
| `BiasWindowSize` | `20` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/VwapWithBehavioralBiasFilterStrategy.cs) | [Python](PY/vwap_with_behavioral_bias_filter_strategy.py)
