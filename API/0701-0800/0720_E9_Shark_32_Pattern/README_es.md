# E9 Shark 32 Pattern — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Tres velas estrictamente anidadas y ruptura posterior; objetivo reflejado del rango y stops porcentuales por lado desde ejecuciones reales.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
H1>H2>H3 && L1<L2<L3
nextClose>H1 -> long, target=H1+(H1-L1)*TargetMultiplier
nextClose<L1 -> short, target=L1-(H1-L1)*TargetMultiplier
stopDistance = A*(long ? StopLossLong : StopLossShort)/100
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `StopLossLong` | `2` |
| `StopLossShort` | `2` |
| `TargetMultiplier` | `1` |
