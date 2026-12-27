# Donchian Sentiment Spike

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Para entrar, el cierre debe superar el canal de Donchian anterior y el sentimiento publicado debe mostrar un movimiento inusual en esa dirección.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
s=published Sentiment; mu=SMA(s,SentimentPeriod); sigma=SD(s,SentimentPeriod)
mid=(U[t-1]+D[t-1])/2

L_entry: C > U[t-1] AND s > mu+SentimentMultiplier*sigma
S_entry: C < D[t-1] AND s < mu-SentimentMultiplier*sigma
X_L: C < mid OR s < 0
X_S: C > mid OR s > 0
```

Proporcione SignalHistoryFile con la cabecera CSV indicada. PublishedAt usa UTC en formato .NET O, con siete dígitos fraccionarios y Z. Solo se admite la última publicación no posterior a OpenTime y con antigüedad máxima SignalMaxAge. Sentiment pertenece a [-1,1], IV es positiva y OI y ratios put/call no son negativos. Filas inválidas y pares instrumento/publicación repetidos impiden iniciar. Datos ausentes o caducados bloquean entradas y cierran posiciones; no se simulan factores a partir de OHLC.

```csv
PublishedAt,SecurityId,Sentiment
```

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

La protección local parte del precio real de entrada, vigila las cotizaciones de compra y venta y cierra toda la posición a mercado. El precio ejecutado puede diferir del nivel de activación.

```text
SL = StopLoss %
TP = 2%
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `DonchianPeriod` | `20` |
| `SentimentPeriod` | `20` |
| `SentimentMultiplier` | `2m` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código fuente

[C#](CS/DonchianWithSentimentSpikeStrategy.cs) | [Python](PY/donchian_with_sentiment_spike_strategy.py)
