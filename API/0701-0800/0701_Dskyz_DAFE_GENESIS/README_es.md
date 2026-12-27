# Dskyz DAFE GENESIS — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Largo con SMA9>SMA30, RSI9>55 y EMA8>EMA21; inverso con RSI9<45 para corto. EMA adversa cierra primero.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
long = SMA(C,9)>SMA(C,30) && RSI(C,9)>55 && EMA(C,8)>EMA(C,21)
short = SMA(C,9)<SMA(C,30) && RSI(C,9)<45 && EMA(C,8)<EMA(C,21)
exitLong = EMA(C,8)<EMA(C,21); exitShort = EMA(C,8)>EMA(C,21)
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `FastSmaLength` | `9` |
| `SlowSmaLength` | `30` |
| `RsiLength` | `9` |
| `LongRsi` | `55` |
| `ShortRsi` | `45` |
| `FastEmaLength` | `8` |
| `SlowEmaLength` | `21` |
