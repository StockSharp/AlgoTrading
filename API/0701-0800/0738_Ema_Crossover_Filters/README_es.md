# Ema Crossover Filters — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Cruce EMA100/200 con filtro EMA9/50; cruce adverso EMA100/50 cierra primero.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
long = crossUp(EMA100,EMA200) && EMA9>EMA50
short = crossDown(EMA100,EMA200) && EMA9<EMA50
exitLong = crossDown(EMA100,EMA50); exitShort = crossUp(EMA100,EMA50)
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `9` |
| `FilterEmaLength` | `50` |
| `MediumEmaLength` | `100` |
| `SlowEmaLength` | `200` |
