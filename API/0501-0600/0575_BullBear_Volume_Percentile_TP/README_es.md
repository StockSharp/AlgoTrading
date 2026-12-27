# BullBear Volume Percentile TP
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La potencia Bull/Bear es `high + low − 2 × EMA(close)`. Tras formar la EMA, su Z-score usa la media y desviación poblacional de `ZLength` valores, incluido el actual. Un cruce estricto al alza de `ZThreshold` fija `+Volume`; uno a la baja de `−ZThreshold` fija `−Volume`. Una entrada opuesta invierte toda la posición ejecutada. Los largos cierran al cruzar cero hacia abajo; los cortos, hacia arriba.

Los percentiles de precio y volumen son rangos inclusivos `count(value ≤ current) / PercentileLength`. Al entrar se fija `factor = volume / SMA(volume) × (0.5 + volumeRank) × (0.5 + priceFactor)`, con `priceFactor = 1 − priceRank` para largos y `priceRank` para cortos. También se fijan tres distancias `ATR × factor × Target1/2/3` desde el precio medio ponderado realmente ejecutado.

Los objetivos cierran tercios acumulados de la cantidad inicial; el tercero cierra todo. El remanente se redondea hacia abajo al paso de volumen. Todas las ventanas deben estar formadas para entrar; desviación cero o volumen inválido impiden nuevas entradas. Los beneficios ya fijados siguen activos sin un nuevo cruce. Se usan cierres terminados y no hay stop-loss independiente.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `EmaLength` | `21` |
| `ZLength` | `252` |
| `ZThreshold` | `1.618` |
| `AtrLength` | `20` |
| `VolumeLength` | `100` |
| `PercentileLength` | `100` |
| `Target1` | `1.618` |
| `Target2` | `2.382` |
| `Target3` | `3.618` |
| `CandleType` | `00:01:00` |
