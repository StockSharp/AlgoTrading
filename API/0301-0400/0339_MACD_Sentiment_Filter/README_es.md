# MACD Sentiment Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

El cruce de cero del histograma MACD solo abre una posición si el sentimiento publicado supera el umbral en la misma dirección.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
h=MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
s=published Sentiment

L_entry: h[t-1] <= 0 AND h > 0 AND s > Threshold
S_entry: h[t-1] >= 0 AND h < 0 AND s < -Threshold
X_L: h <= 0 OR s < 0
X_S: h >= 0 OR s > 0
```

Proporcione SignalHistoryFile con la cabecera CSV indicada. PublishedAt usa UTC en formato .NET O, con siete dígitos fraccionarios y Z. Solo se admite la última publicación no posterior a OpenTime y con antigüedad máxima SignalMaxAge. Sentiment pertenece a [-1,1], IV es positiva y OI y ratios put/call no son negativos. Filas inválidas y pares instrumento/publicación repetidos impiden iniciar. Datos ausentes o caducados bloquean entradas y cierran posiciones; no se simulan factores a partir de OHLC.

```csv
PublishedAt,SecurityId,Sentiment
```

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`CooldownBars`

La protección local parte del precio real de entrada, vigila las cotizaciones de compra y venta y cierra toda la posición a mercado. El precio ejecutado puede diferir del nivel de activación.

```text
SL = StopLoss %
TP = 2%
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `Threshold` | `0.5m` |
| `CooldownBars` | `24` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código fuente

[C#](CS/MacdWithSentimentFilterStrategy.cs) | [Python](PY/macd_with_sentiment_filter_strategy.py)
