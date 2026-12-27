# Bollinger Band Touch with SMI and MACD Angle Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This long-only strategy uses current-inclusive Bollinger bands and the angles of true SMI and the MACD histogram. For `SmiLength`, let `D = close − (highest high + lowest low) / 2` and `R = highest high − lowest low`. Smooth D and R twice with EMA of `SmiSignalLength`; SMI is `200 × smoothed D / smoothed R` (zero for a zero range). MACD histogram is `EMA(MacdFast) − EMA(MacdSlow) − EMA(MacdSignal)` of that MACD line.

Each angle is `atan(current − previous) × 180 / pi`. From flat, close at or below the lower band, `0 < SMI angle < SmiAngleThreshold`, and `0 < histogram angle < MacdAngleThreshold` open a long. Close at or above the upper band exits the full long. All windows and previous values must be ready. MACD angle uses raw quote-price differences and therefore depends on the instrument's price units. Default candles are one hour; there is no protective stop.

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `SmiLength` | `14` |
| `SmiSignalLength` | `3` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `SmiAngleThreshold` | `60` |
| `MacdAngleThreshold` | `50` |
| `CandleType` | `01:00:00` |
