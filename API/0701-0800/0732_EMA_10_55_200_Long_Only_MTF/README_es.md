# EMA 10 55 200 Long Only MTF — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Solo largos con cruces EMA10/55/200/500 y confirmación diaria/semanal completada; cruce adverso o stop del 5% cierra.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
long = flat && dailyEMA55>dailyEMA200 && weeklyEMA55>weeklyEMA200
    && ((crossUp(EMA10,EMA55) && H>EMA55) || crossUp(EMA55,EMA200) || crossUp(EMA10,EMA500))
exit = crossDown(EMA10,EMA200) || crossDown(EMA10,EMA500) || C<=A*(1-StopLossPercent/100)
higher frames: completed observations only
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

Se conservan los valores publicados. El mes incluido de 2024 no cubre 2025 ni calentamientos de 12×30 días o 200 semanas. Las pruebas verifican estos límites y declaran perfiles mecánicos más cortos o con fechas trasladadas.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `4 h` |
| `EmaLength1` | `10` |
| `EmaLength2` | `55` |
| `EmaLength3` | `200` |
| `EmaLength4` | `500` |
| `DailyCandleType` | `1 d` |
| `WeeklyCandleType` | `7 d` |
| `StopLossPercent` | `5` |
