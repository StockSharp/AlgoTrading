# Donchian WMA Crossover — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Solo largos en 2025: el mínimo Donchian cruza WMA; sale por beneficio del 0,01%, cruce adverso con WMA descendente o cambio de año.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
D = min(L,DonchianLength); W = WMA(C,WmaLength)
long = year(OpenTime)==TradingYear && crossUp(D,W)
exit = C>=A*(1+TakeProfitPercent/100)
    || (crossDown(D,W) && W<prior(W)) || year(OpenTime)!=TradingYear
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

Se conservan los valores publicados. El mes incluido de 2024 no cubre 2025 ni calentamientos de 12×30 días o 200 semanas. Las pruebas verifican estos límites y declaran perfiles mecánicos más cortos o con fechas trasladadas.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `5 min` |
| `DonchianLength` | `7` |
| `WmaLength` | `62` |
| `TakeProfitPercent` | `0.01` |
| `TradingYear` | `2025` |
