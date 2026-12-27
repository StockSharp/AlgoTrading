# Aurora Divergence — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Divergencia de pendientes precio/OBV con MA superior terminada, z-score y ATR opcionales; protección, duración máxima y pausa tras salida.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
OBV += sign(C-prior(C))*V
long = slope(C,Lookback)<0 && slope(OBV,Lookback)>0
    && (!IsHtfFilterEnabled || C>completedHTFSMA)
    && (!UseZFilter || z(C,ZLength)<=-ZThreshold) && ATR>AtrThreshold
short = mirrored conditions
exit = ATR stop/target || barsHeld>=MaxBarsInTrade
nextEntry = postExitAcceptedBars>=CooldownBars
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `Lookback` | `20` |
| `ZLength` | `20` |
| `ZThreshold` | `1` |
| `UseZFilter` | `false` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `AtrLength` | `14` |
| `AtrThreshold` | `0` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
| `MaxBarsInTrade` | `50` |
| `CooldownBars` | `5` |
| `IsHtfFilterEnabled` | `true` |
