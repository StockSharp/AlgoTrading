# Dubic Ema — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Canal EMA de máximos/mínimos con filtros de rango/ATR; stop ATR o fijo, objetivo porcentual y SAR opcional gestionan exposición.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
upper = EMA(H,EmaLength); lower = EMA(L,EmaLength)
entry = C>upper -> long; C<lower -> short
filters = range>=MinimumRangeAtr*ATR && 100*ATR/C>=MinimumAtrPercent
stopDistance = StopMode==ATR ? ATR*StopAtrMultiplier : A*StopLossPercent/100
exit = stop || percentage target || (IsSarEnabled && adverse ParabolicSAR)
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength` | `20` |
| `RangeLength` | `20` |
| `MinimumRangeAtr` | `1` |
| `MinimumAtrPercent` | `0` |
| `AtrPeriod` | `14` |
| `IsSarEnabled` | `false` |
| `StopMode` | `ATR` |
| `StopAtrMultiplier` | `2` |
| `StopLossPercent` | `2` |
| `TakeProfitPercent` | `4` |
