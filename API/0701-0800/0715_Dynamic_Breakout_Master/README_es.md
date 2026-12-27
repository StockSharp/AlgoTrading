# Dynamic Breakout Master — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Ruptura o retesteo Donchian con medias, RSI, volumen, ATR y sesión; riesgo de cuenta dividido por distancia del stop determina cantidad.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
breakout = C>max(previous highs) || C<min(previous lows)
retest = candle retests latest breakout boundary and closes beyond it
filters = MA direction && RsiOversold<RSI<RsiOverbought
    && ATR>AtrMultiplier && V>mean(previous volumes) && UTC session
quantity = floor(min(AccountSize*RiskPerTrade/100/(ATR*StopAtrMultiplier),MaxVolume)/VolumeStep)*VolumeStep
exit = ATR stop/trail || RewardRatio target || RSI extreme || adverse MA alignment
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `DonchianLength` | `20` |
| `Ma1Length` | `20` |
| `Ma2Length` | `50` |
| `Ma1IsEma` | `true` |
| `Ma2IsEma` | `true` |
| `RsiPeriod` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `0` |
| `VolumeLength` | `20` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `RiskPerTrade` | `1` |
| `RewardRatio` | `2` |
| `AccountSize` | `100000` |
| `StopAtrMultiplier` | `2` |
| `TrailingStopAtrMultiplier` | `2` |
