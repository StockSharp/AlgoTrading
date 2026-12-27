# Demo GPT Day Trading Scalping — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Dos velas alcistas con hueco estricto y volumen confirmado abren solo largos; la condición bajista inversa cierra todo. EMA, VWAP y Camarilla son referencias.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
volumeHigh = V > mean(V[-VolumeLookback:-1])
long = prior(C>O) && C>O && O>prior(C) && volumeHigh
exitLong = prior(C<O) && C<O && O<prior(C) && volumeHigh
VWAP(day) = sum(((H+L+C)/3)*V) / sum(V)
H3,L3 = priorDayClose +/- 1.1*(priorDayHigh-priorDayLow)/4
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength` | `20` |
| `VolumeLookback` | `20` |

