# Day Trading Strategy with Risk Management
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy enters long when the fast EMA crosses above the slow EMA while RSI is below the overbought level. It enters short when the fast EMA crosses below the slow EMA while RSI is above the oversold level. Risk management uses fixed take profit and stop loss percentages.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

Native protection is evaluated on price updates using actual fills. Entry filters do not suppress protective exits. Zero disables an optional protection leg.

```text
F = EMA(Close,FastEmaPeriod); S = EMA(Close,SlowEmaPeriod); R = WilderRSI(Close,RsiLength)
previousF <= previousS and F > S and R < RsiOverbought and Position <= 0 => target +Volume
previousF >= previousS and F < S and R > RsiOversold and Position >= 0 => target -Volume
no RSI confirmation => no entry
native TakeProfitPercent and StopLossPercent protect actual filled entries on price updates
protection is fixed percentage distance, without trailing
reversals order Volume + abs(actual opposing Position)
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `FastEmaPeriod` | `20` |
| `SlowEmaPeriod` | `50` |
| `RsiLength` | `14` |
| `RsiOverbought` | `70` |
| `RsiOversold` | `30` |
| `TakeProfitPercent` | `2` |
| `StopLossPercent` | `1` |
