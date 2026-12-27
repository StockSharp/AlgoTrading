# Dskyz Adaptive Futures Elite — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Cruces de dos medias adaptativas Kaufman, confirmados opcionalmente por RSI y tendencia EMA.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
ER = abs(C-C[length])/sum(abs(priceChanges),length)
SC = (ER*(2/(FastSmoothing+1)-2/(SlowSmoothing+1))+2/(SlowSmoothing+1))^2
KAMA += SC*(C-KAMA)
long/short = fastKAMA/slowKAMA crossover with optional RSI/trend filters
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `FastSmoothing` | `2` |
| `SlowSmoothing` | `30` |
| `IsRsiFilterEnabled` | `true` |
| `RsiLength` | `14` |
| `RsiThreshold` | `50` |
| `IsTrendFilterEnabled` | `true` |
| `TrendLength` | `100` |
