# CANX MA Crossover Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy trades EMA crossovers of the median price (HL2). A long position is opened when the fast EMA crosses above the slow EMA. If long-only mode is disabled, a short position is opened when the fast EMA crosses below the slow EMA. A start year filter prevents trading before the specified year.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HL2 = (high + low) / 2
fast = EMA(HL2, FastEmaPeriod)
slow = EMA(HL2, FastEmaPeriod * Multiplier)
UTC_year < StartYear -> no_new_signal
cross_up(fast, slow) -> target = +Volume
cross_down(fast, slow) -> target = 0 if IsLongOnly else -Volume
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `FastEmaPeriod` | `12` |
| `Multiplier` | `3` |
| `IsLongOnly` | `true` |
| `StartYear` | `2000` |
| `CandleType` | `00:01:00` |
