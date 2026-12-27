# Stochastic Implied Volatility Skew

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia compara la IV de las puts menos la de las calls con su media. Compra con un diferencial alto y un estocástico K bajo, y abre un corto con la combinación opuesta.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
Kraw=100*(C-lowest(L,StochLength))/(highest(H,StochLength)-lowest(L,StochLength))
K=SMA(Kraw,StochK); D=SMA(K,StochD)
skew=published PutIv-published CallIv; mean=SMA(skew,IvPeriod)

L_entry: K < 25 AND skew > mean
S_entry: K > 75 AND skew < mean
X_L: K >= 50
X_S: K <= 50
```

Las ventanas de suavizado K y D deben formarse antes de operar.

Proporcione SignalHistoryFile con la cabecera CSV indicada. PublishedAt usa UTC en formato .NET O, con siete dígitos fraccionarios y Z. Solo se admite la última publicación no posterior a OpenTime y con antigüedad máxima SignalMaxAge. Sentiment pertenece a [-1,1], IV es positiva y OI y ratios put/call no son negativos. Filas inválidas y pares instrumento/publicación repetidos impiden iniciar. Datos ausentes o caducados bloquean entradas y cierran posiciones; no se simulan factores a partir de OHLC.

```csv
PublishedAt,SecurityId,CallIv,PutIv
```

Las nuevas entradas requieren posición nula. Con una posición abierta se prioriza la salida. Una orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente bloquea otra solicitud.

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
| `StochLength` | `14` |
| `StochK` | `3` |
| `StochD` | `3` |
| `IvPeriod` | `20` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código fuente

[C#](CS/StochasticImpliedVolatilitySkewStrategy.cs) | [Python](PY/stochastic_implied_volatility_skew_strategy.py)
