# Combo 2/20 EMA & CCI Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Combines a custom 2/20 EMA signal with CCI trend confirmation. Enters long when both indicators are bullish, short when both bearish, and exits otherwise.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
fast = EMA(close, FastEmaLength)
slow = EMA(close, SlowEmaLength)
CCI = typical_price_CCI(CciLength)
target = +Volume if fast > slow && CCI > 0
    else -Volume if fast < slow && CCI < 0 else 0
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `FastEmaLength` | `2` |
| `SlowEmaLength` | `20` |
| `CciLength` | `20` |
| `CandleType` | `00:01:00` |
