# Hull MA Volatility Contraction

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
h=Hull(C,HmaPeriod); a=ATR(AtrPeriod)
squeeze = a < SMA(a,AtrPeriod)-VolatilityContractionFactor*SD(a,AtrPeriod)

L_entry: h > h[t-1] AND squeeze
S_entry: h < h[t-1] AND squeeze
X_L: h < h[t-1]
X_S: h > h[t-1]
```

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = 2 %
TP = 2 %
```

## Default parameters

| Parameter | Default |
|---|---|
| `HmaPeriod` | `9` |
| `AtrPeriod` | `14` |
| `VolatilityContractionFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Source

[C#](CS/HullMaVolatilityContractionStrategy.cs) | [Python](PY/hull_ma_volatility_contraction_strategy.py)
