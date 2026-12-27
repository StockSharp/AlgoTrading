# EMA Crossover Short Focus Trailing Stop — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

EMA13≥33 largo, si no corto; salidas asimétricas EMA13/33 y EMA13/25, con trailing activado y medido en ticks.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
long = EMA13>=EMA33; short = EMA13<EMA33
exitLong = EMA13<EMA33; exitShort = EMA13>EMA25
trailActive = favorable(bestClose-A)>=TrailOffset*PriceStep
trailExit = adverse(bestClose-C)>=TrailDistance*PriceStep
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `ShortEmaLength` | `13` |
| `MidEmaLength` | `25` |
| `LongEmaLength` | `33` |
| `TrailDistance` | `10` |
| `TrailOffset` | `2` |
