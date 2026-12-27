# CE XAU/USDT Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy goes long when the close price crosses above its SMA and goes short when the close crosses below the SMA.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
average = SMA(close, SmaPeriod)
cross_up(close, average) -> target = +Volume
cross_down(close, average) -> target = -Volume
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `SmaPeriod` | `14` |
| `CandleType` | `00:01:00` |
