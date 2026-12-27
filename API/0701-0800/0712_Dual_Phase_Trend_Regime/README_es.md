# Dual Phase Trend Regime — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Reajusta periódicamente regímenes de volatilidad y combina cambios de régimen con cruces de pendientes de regresión seleccionables.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
return = C/prior(C)-1
volatility = SMA(SD(return,VolatilityPeriod),Smoothing)
threshold = mean(last CurrentPeriod volatility), refit after RefitInterval intervening observations
highRegime = volatility>threshold
regimeSignal = regime changed ? sign(highRegime ? fastRegressionSlope : slowRegressionSlope) : 0
oscillatorSignal = cross(fastRegressionSlope-slowRegressionSlope,0)
SignalSource = Both | Regime | Oscillator
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `VolatilityPeriod` | `20` |
| `CurrentPeriod` | `50` |
| `RefitInterval` | `10` |
| `Smoothing` | `5` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `SignalSource` | `Both` |
| `TradeDirection` | `Both` |
