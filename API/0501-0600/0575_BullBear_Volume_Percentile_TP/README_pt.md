# BullBear Volume Percentile TP
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A força Bull/Bear é `high + low − 2 × EMA(close)`. Após formar a EMA, o Z-score usa média e desvio padrão populacional de `ZLength` valores, incluindo o atual. Um cruzamento estrito acima de `ZThreshold` define `+Volume`; abaixo de `−ZThreshold`, `−Volume`. Uma entrada oposta reverte toda a posição executada. A compra encerra ao cruzar zero para baixo e a venda ao cruzar para cima.

Os percentis de preço e volume são posições inclusivas `count(value ≤ current) / PercentileLength`. Na entrada, fixa-se `factor = volume / SMA(volume) × (0.5 + volumeRank) × (0.5 + priceFactor)`, com `priceFactor = 1 − priceRank` para compras e `priceRank` para vendas. Também se fixam três distâncias `ATR × factor × Target1/2/3`, medidas a partir do preço médio ponderado realmente executado.

Os alvos encerram terços cumulativos da quantidade inicial; o terceiro encerra tudo. O saldo é arredondado para baixo ao passo de volume. Todas as janelas precisam estar formadas; desvio zero ou volume inválido impedem novas entradas. Os alvos existentes continuam ativos sem novo cruzamento. As decisões usam fechamentos concluídos; não há stop-loss separado.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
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
