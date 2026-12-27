# Divergence For Many Indicators — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Los pivotes confirmados comparan RSI e histograma MACD; las divergencias regulares suficientes determinan entrada o giro.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
M = EMA(C,MacdFastPeriod)-EMA(C,MacdSlowPeriod)
histogram = M-EMA(M,MacdSignalPeriod)
oscillators = [RSI(C,RsiPeriod),histogram]
bull = priceLow<priorPivotLow && oscillator>priorPivotOscillator
bear = priceHigh>priorPivotHigh && oscillator<priorPivotOscillator
entry = count(agreeing regular divergence votes)>=MinDivergence
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `RsiPeriod` | `14` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `MinDivergence` | `2` |
| `PivotLeft` | `3` |
| `PivotRight` | `3` |
