# Ema Cross Macd Session Start — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Cruces EMA confirmados por MACD; primera vela UTC puede entrar ya alineada. Giro o fin de sesión cierra; admite noche.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
MACDHistogram = EMA(C,MacdFastPeriod)-EMA(C,MacdSlowPeriod)-EMA(MACD,MacdSignalPeriod)
long = UTC session && (fast/slow EMA up-cross || first session candle already bullish) && histogram>0
short = mirrored; exit = adverse fast/slow EMA cross || outside session
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `5 min` |
| `FastEmaLength` | `9` |
| `SlowEmaLength` | `21` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `SessionStartHour` | `9` |
| `SessionEndHour` | `18` |
