# Double Vegas SuperTrend Enhanced — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Dos SuperTrend adaptan multiplicadores a la volatilidad Vegas; dirección, días de tenencia y protección porcentual gestionan ejecuciones reales.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
adapt_i = Multiplier_i*(1+VolatilityAdjustment_i*SD(C,VegasWindow_i)/mean(C,VegasWindow_i))
ST_i = SuperTrend(ATR(AtrPeriod_i),adapt_i)
long/short = both ST directions agree && TradeDirection allows entry
TPSLCondition = Both | Stop | Profit | None
holdExit = UseHoldDays && CurrentTime-firstActualFillTime>=HoldDays*24h
firstActualFillTime resets when a filled order changes the position side
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `VegasWindow1` | `20` |
| `Multiplier1` | `3` |
| `VolatilityAdjustment1` | `1` |
| `AtrPeriod2` | `20` |
| `VegasWindow2` | `40` |
| `Multiplier2` | `4` |
| `VolatilityAdjustment2` | `1` |
| `TradeDirection` | `Both` |
| `UseHoldDays` | `false` |
| `HoldDays` | `5` |
| `TPSLCondition` | `Both` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
