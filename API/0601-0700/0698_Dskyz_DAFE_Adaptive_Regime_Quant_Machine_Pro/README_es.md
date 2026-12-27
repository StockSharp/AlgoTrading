# Dskyz DAFE Adaptive Regime Quant Machine Pro — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

ADX separa tendencia/rango; patrones cerca de soporte/resistencia requieren MA o Bollinger y protección ATR.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
trendRegime = ADX(AdxPeriod)>=AdxThreshold
support/resistance = preceding SupportResistanceLength low/high
bullPattern = green engulfing || lowerWick>=2*body
bearPattern = red engulfing || upperWick>=2*body
long = bullPattern && L<=support+NearAtr*ATR
    && (trendRegime ? C>SMA(C,MaLength) : L<=BB.lower)
short = mirrored conditions; stop/target distances = ATR*[StopAtrMultiplier,ProfitAtrMultiplier]
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `MaLength` | `50` |
| `AtrPeriod` | `14` |
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25` |
| `SupportResistanceLength` | `20` |
| `NearAtr` | `1` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
