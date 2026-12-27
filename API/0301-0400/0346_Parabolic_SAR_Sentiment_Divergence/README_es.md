# Parabolic SAR Sentiment Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
s=SAR(StartAf,MaxAf); div=divergence(H,L,published Sentiment,DivergenceLookback)
best=max(closed C since fill) for long; min(closed C since fill) for short

L_entry: div > 0 AND C > s
S_entry: div < 0 AND C < s
X_L: C < s OR C <= 0.98*best OR C >= 1.02*E
X_S: C > s OR C >= 1.02*best OR C <= 0.98*E
```

La divergencia compara dos ventanas anteriores disjuntas de DivergenceLookback velas, sin incluir la actual. Un mínimo de precio menor con oscilador mayor en ese mínimo es alcista; un máximo mayor con oscilador menor es bajista. Los empates eligen el extremo anterior y se prioriza la divergencia alcista.

Proporcione SignalHistoryFile con la cabecera CSV indicada. PublishedAt usa UTC en formato .NET O, con siete dígitos fraccionarios y Z. Solo se admite la última publicación no posterior a OpenTime y con antigüedad máxima SignalMaxAge. Sentiment pertenece a [-1,1], IV es positiva y OI y ratios put/call no son negativos. Filas inválidas y pares instrumento/publicación repetidos impiden iniciar. Datos ausentes o caducados bloquean entradas y cierran posiciones; no se simulan factores a partir de OHLC.

```csv
PublishedAt,SecurityId,Sentiment
```

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`CooldownBars`

El stop móvil del 2% y el objetivo del 2% se comprueban al cierre de velas terminadas y se ejecutan a mercado. La referencia comienza en el precio real ejecutado y solo avanza con cierres favorables. No hay orden protectora nativa intravela.

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `StartAf` | `0.02m` |
| `MaxAf` | `0.2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |
| `DivergenceLookback` | `5` |

## Código fuente

[C#](CS/ParabolicSarSentimentDivergenceStrategy.cs) | [Python](PY/parabolic_sar_sentiment_divergence_strategy.py)
