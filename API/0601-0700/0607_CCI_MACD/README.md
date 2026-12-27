# CCI MACD

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Combines Commodity Channel Index crossovers with a MACD filter and EMA/ATR bands to trade in the trend direction.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
CCI = typical_price_CCI(CciLength)
MACD = EMA(close, MacdFast) - EMA(close, MacdSlow)
fast = EMA(close, EmaFastLength); slow = EMA(close, EmaSlowLength)
ATR = Wilder_ATR(AtrLength)
cross_up(CCI, 0) && MACD > 0 && close > fast && close > slow && close < fast + AtrMultiplier * ATR -> target = +Volume
cross_down(CCI, 0) && MACD < 0 && close < fast && close < slow && close > fast - AtrMultiplier * ATR -> target = -Volume
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CciLength` | `20` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `EmaFastLength` | `125` |
| `EmaSlowLength` | `750` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `2` |
| `CandleType` | `00:01:00` |
