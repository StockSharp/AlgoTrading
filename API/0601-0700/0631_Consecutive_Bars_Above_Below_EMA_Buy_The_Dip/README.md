# Consecutive Bars Above Below EMA Buy The Dip

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategy buys after several consecutive closes below a moving average and exits when price closes above the previous high.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
average = EMA(close, AverageLength) if IsEma else SMA(close, AverageLength)
below_count = below_count + 1 if close < average else 0
flat && below_count >= ConsecutiveBars -> target = +Volume
long && close > previous_high -> target = 0
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `AverageLength` | `20` |
| `ConsecutiveBars` | `3` |
| `IsEma` | `true` |
| `CandleType` | `00:01:00` |
