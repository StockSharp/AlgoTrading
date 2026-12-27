# CCI Put Call Ratio Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
c=CCI(CciPeriod); p=published PutCallRatio
distance=AtrMultiplier*ATR(14)[entry]

L_entry: C < C[t-1] AND p > p[t-1] AND c[t-1] >= -100 AND c < -100
S_entry: C > C[t-1] AND p < p[t-1] AND c[t-1] <= 100 AND c > 100
X_L: c >= 20 OR C <= E-distance
X_S: c <= -20 OR C >= E+distance
```

Proporcione SignalHistoryFile con la cabecera CSV indicada. PublishedAt usa UTC en formato .NET O, con siete dígitos fraccionarios y Z. Solo se admite la última publicación no posterior a OpenTime y con antigüedad máxima SignalMaxAge. Sentiment pertenece a [-1,1], IV es positiva y OI y ratios put/call no son negativos. Filas inválidas y pares instrumento/publicación repetidos impiden iniciar. Datos ausentes o caducados bloquean entradas y cierran posiciones; no se simulan factores a partir de OHLC.

```csv
PublishedAt,SecurityId,PutCallRatio
```

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`CooldownBars`

La distancia ATR queda fijada en la señal de entrada. El stop se mide desde el precio medio real ejecutado, se comprueba al cierre de las velas y se ejecuta a mercado; no es móvil. No hay objetivo de beneficio.

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `CciPeriod` | `20` |
| `AtrMultiplier` | `2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código fuente

[C#](CS/CciPutCallRatioDivergenceStrategy.cs) | [Python](PY/cci_put_call_ratio_divergence_strategy.py)
