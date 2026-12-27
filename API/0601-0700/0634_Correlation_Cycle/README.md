# Correlation Cycle Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy implements John Ehlers' Correlation Cycle, Correlation Angle and Market State concepts. It computes the correlation between price and sine/cosine components to obtain a correlation angle. When the angle is stable and above zero the strategy enters a long position. When the angle is stable and below zero it enters a short position.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
x[k] = close[k_bars_ago], k = 0 .. Period-1
real = Pearson(x[k], cos(2*pi*k/Period))
imaginary = Pearson(x[k], -sin(2*pi*k/Period))
angle = atan2(-imaginary, real) * 180/pi
if angle < previous_angle && previous_angle - angle < 270: angle = previous_angle
stable = abs(angle - previous_angle) < MarketStateThreshold
target = +Volume if stable && angle > 0 else -Volume if stable && angle < 0 else 0
undefined_correlation -> no_signal
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `Period` | `20` |
| `MarketStateThreshold` | `9` |
| `CandleType` | `00:01:00` |
