# Double AI Super Trend Trading — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Exige acuerdo de ambos SuperTrend y sus WMA de precio/línea; la primera banda ATR cierra al cambiar de dirección.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
ST_i = SuperTrend(ATR(AtrPeriod_i),Multiplier_i)
long = ST_1.up && ST_2.up && WMA(C,WmaLength1)>WMA(ST_1.line,WmaLength1)
    && WMA(C,WmaLength2)>WMA(ST_2.line,WmaLength2)
short = mirrored conditions
exitLong = !ST_1.up; exitShort = ST_1.up
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `Multiplier1` | `3` |
| `AtrPeriod2` | `20` |
| `Multiplier2` | `4` |
| `WmaLength1` | `10` |
| `WmaLength2` | `20` |
