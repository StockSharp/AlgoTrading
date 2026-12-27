# Ichimoku Volatility Contraction

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

When ATR contracts, the close must clear the Ichimoku cloud. The order of Tenkan and Kijun must confirm the same direction.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

```text
T,K,A,B=Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
a=ATR(AtrPeriod); squeeze=a <= SMA(a,AtrPeriod)-DeviationFactor*SD(a,AtrPeriod)

L_entry: squeeze AND C > max(A,B) AND T > K
S_entry: squeeze AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A and B are the displaced Senkou values of the StockSharp Ichimoku indicator. Price between the cloud boundaries does not permit an entry.

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

Stop loss is 1% and take profit is 2%. Local protection measures from the actual entry fill, monitors bid and ask, and closes the full position at market. The fill can differ from the trigger price.

## Default parameters

| Parameter | Default |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `AtrPeriod` | `14` |
| `DeviationFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/IchimokuVolatilityContractionStrategy.cs) | [Python](PY/ichimoku_volatility_contraction_strategy.py)
