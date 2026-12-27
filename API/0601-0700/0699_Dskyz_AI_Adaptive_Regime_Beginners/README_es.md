# Dskyz AI Adaptive Regime Beginners — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La alineación EMA necesita ADX; stop y objetivo ATR preceden al cambio de tendencia.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
long = EMA(C,FastEmaLength)>EMA(C,SlowEmaLength) && ADX>=AdxThreshold
short = mirrored conditions
stopDistance = ATR*StopAtrMultiplier; targetDistance = ATR*ProfitAtrMultiplier
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `9` |
| `SlowEmaLength` | `21` |
| `AdxPeriod` | `14` |
| `AdxThreshold` | `20` |
| `AtrPeriod` | `14` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
