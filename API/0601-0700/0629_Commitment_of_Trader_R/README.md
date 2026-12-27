# Commitment of Trader R Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy uses the Williams %R indicator to detect overbought and oversold conditions. A simple moving average acts as an optional trend filter.

A long trade is opened when Williams %R rises above the upper threshold and the closing price is above the SMA. A short trade is opened when Williams %R falls below the lower threshold and price is below the SMA. Positions are closed when the oscillator leaves the signal zone.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
high = highest_high(WilliamsPeriod); low = lowest_low(WilliamsPeriod)
R = -100 * (high - close) / (high - low)
flat_range -> no_signal
held_long && R < UpperThreshold -> target = 0
held_short && R > LowerThreshold -> target = 0
otherwise R > UpperThreshold && (!SmaEnabled || close > SMA(close, SmaLength)) -> target = +Volume
otherwise R < LowerThreshold && (!SmaEnabled || close < SMA(close, SmaLength)) -> target = -Volume
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `WilliamsPeriod` | `252` |
| `UpperThreshold` | `-10` |
| `LowerThreshold` | `-90` |
| `SmaEnabled` | `true` |
| `SmaLength` | `200` |
| `CandleType` | `1.00:00:00` |
