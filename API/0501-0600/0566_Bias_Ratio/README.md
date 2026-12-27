# Bias Ratio Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The Bias Ratio strategy trades breakouts based on price deviation from long-term moving averages. It compares the close price to both an exponential moving average (EMA) and a simple moving average (SMA). A long position is opened when price exceeds the EMA by a specified ratio, while a short position is opened when price falls below the SMA by the same ratio.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := C/EMA(MaPeriod)>=1+BiasThreshold
S := C/SMA(MaPeriod)<=1-BiasThreshold
BiasThreshold := raw_ratio
opposite_signal => reverse_full_position
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 1 min |
| MaPeriod | 200 |
| BiasThreshold | 0.025 |

## Source

- [C#](CS/BiasRatioStrategy.cs)
- [Python](PY/bias_ratio_strategy.py)
