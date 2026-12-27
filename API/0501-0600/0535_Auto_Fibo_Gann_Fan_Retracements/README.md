# Auto Fibonacci and Gann Fan Retracements Combo

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This analytical strategy submits no orders. It publishes and logs FibonacciLevels and GannLevels instead of introducing unrelated trading rules.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
orders := 0
swing_high/low := newest_observed_rolling_extreme(ChannelLength)
FibonacciLevels := last_swing-swing_range*{0,0.236,0.382,0.5,0.618,0.786,1}
slope := swing_range/observed_bars_between_swings
GannLevels := last_swing+slope*{1/8,1/4,1/3,1/2,1,2,3,4,8}*(elapsed_bars+1)
outputs := public_readonly_levels + log
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 1 min |
| ChannelLength | 20 |

## Source

- [C#](CS/AutoFiboGannFanRetracementsStrategy.cs)
- [Python](PY/auto_fibo_gann_fan_retracements_strategy.py)
