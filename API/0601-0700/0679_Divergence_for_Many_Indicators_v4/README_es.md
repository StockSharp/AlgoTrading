# Divergence for Many Indicators v4 — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Siete indicadores votan divergencias regulares en pivotes confirmados; dos votos confirman y la protección porcentual tiene prioridad.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
oscillators = [RSI, MACDHistogram, Stochastic, CCI, C-C[MomentumPeriod], OBV, MFI]
OBV += sign(C-prior(C))*V
MFI = 100*sum(positiveTypicalMoney)/(sum(positiveTypicalMoney)+sum(negativeTypicalMoney))
entry = count(agreeing regular divergence votes)>=MinDivergence
exit = adverse StopLossPercent || favorable TakeProfitPercent || opposite divergence
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `5 min` |
| `PivotLeft` | `5` |
| `PivotRight` | `5` |
| `MinDivergence` | `2` |
| `RsiPeriod` | `14` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `StochasticPeriod` | `14` |
| `CciPeriod` | `20` |
| `MomentumPeriod` | `10` |
| `MfiPeriod` | `14` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
