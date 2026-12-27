# Dema RSI Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy trades crossovers between the RSI of a double exponential moving average and its smoothed value. A long position opens when the RSI crosses above the smoothed line and a short position opens on the opposite crossover. Positions can be protected with take profit, trailing stop and an optional trading session filter.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

Native protection is evaluated on price updates using actual fills. Entry filters do not suppress protective exits. Zero disables an optional protection leg.

```text
EMA1 = EMA(Close,MaLength); only formed EMA1 values enter EMA2 = EMA(EMA1,MaLength)
DEMA = 2*EMA1-EMA2; only formed EMA2 values enter WilderRSI(DEMA,RsiLength)
only formed, nonempty RSI values enter S = SMA(RSI,RsiSmoothingLength)
previousRSI <= previousS and RSI > S and Position <= 0 => target +Volume
previousRSI >= previousS and RSI < S and Position >= 0 => target -Volume
UseSession=true gates entries by current UTC decision time in [SessionStart,SessionEnd)
overnight sessions wrap midnight; equal start/end means unrestricted
TakeProfitPoints/TrailStopPoints are minimum-price ticks; zero disables that protection leg
enabled native market protection uses actual fills and can exit outside the entry session
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `RsiLength` | `14` |
| `RsiSmoothingLength` | `5` |
| `TakeProfitPoints` | `0` |
| `TrailStopPoints` | `0` |
| `UseSession` | `false` |
| `SessionStart` | `TimeSpan.FromHours(9)` |
| `SessionEnd` | `TimeSpan.FromHours(17)` |
