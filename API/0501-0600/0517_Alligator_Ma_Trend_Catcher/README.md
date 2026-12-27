# Alligator + MA Trend Catcher Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy combines the Bill Williams Alligator with a 200-period EMA trend filter. A long position is opened when price is above the trendline and the Alligator lines (lips, teeth, jaw) are aligned upward. A short position is opened when price is below the trendline and the Alligator lines are aligned downward. Positions are closed when the opposite alignment occurs.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
median := (H+L)/2
jaw/teeth/lips := shifted_SMMA(median, respective_length, respective_shift)
L := lips>teeth>jaw && C>EMA(TrendlineLength)
S := lips<teeth<jaw && C<EMA(TrendlineLength)
X_L := lips<teeth<jaw
X_S := lips>teeth>jaw
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| JawLength | 13 |
| TeethLength | 8 |
| LipsLength | 5 |
| TrendlineLength | 200 |
| CandleType | 30 min |
| CooldownBars | 30 |
| JawShift | 8 |
| TeethShift | 5 |
| LipsShift | 3 |

## Source

- [C#](CS/AlligatorMaTrendCatcherStrategy.cs)
- [Python](PY/alligator_ma_trend_catcher_strategy.py)
