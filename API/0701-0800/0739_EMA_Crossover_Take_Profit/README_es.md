# EMA Crossover Take Profit — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Cruces EMA20/50, EMA200 de referencia; cuatro objetivos del rango señal desde ejecución real y stop del 3%. Cierre completo.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
entry = EMA20/EMA50 crossover; reference = EMA(C,ReferenceEmaLength)
range = signalHigh-signalLow; target_i = A+sign(position)*range*TargetMultiplier_i
exit = any target reached || adverse A*StopLossPercent/100
CandleDirection = sign(EMA20-EMA50)
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

Las velas terminadas se dibujan verdes con EMA rápida ≥ lenta y rojas en caso contrario.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `20` |
| `SlowEmaLength` | `50` |
| `ReferenceEmaLength` | `200` |
| `TargetMultiplier1` | `1` |
| `TargetMultiplier2` | `2` |
| `TargetMultiplier3` | `3` |
| `TargetMultiplier4` | `4` |
| `StopLossPercent` | `3` |
