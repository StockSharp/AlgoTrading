# ADX Sentiment Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

El ADX descarta tendencias débiles. La dirección del cruce de +DI y −DI debe coincidir con el cambio del sentimiento publicado durante SentimentPeriod.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
a,+DI,-DI=ADX(AdxPeriod); s=published Sentiment
m=s[t]-s[t-SentimentPeriod]

L_entry: a >= AdxThreshold AND +DI[t-1] <= -DI[t-1] AND +DI > -DI AND m > 0
S_entry: a >= AdxThreshold AND +DI[t-1] >= -DI[t-1] AND +DI < -DI AND m < 0
X_L: a < 20 OR m < 0
X_S: a < 20 OR m > 0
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
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `SentimentPeriod` | `5` |
| `StopLoss` | `2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código fuente

[C#](CS/AdxSentimentMomentumStrategy.cs) | [Python](PY/adx_sentiment_momentum_strategy.py)
