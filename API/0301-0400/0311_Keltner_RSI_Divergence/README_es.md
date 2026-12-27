# Keltner RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
p = EMA(C,EmaPeriod); a = ATR(AtrPeriod); r = RSI(RsiPeriod)
div = divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C <= p-AtrMultiplier*a+0.1*a
S_entry: div < 0 AND C >= p+AtrMultiplier*a-0.1*a
X_L: C >= p OR r >= 50
X_S: C <= p OR r <= 50
```

La divergencia compara dos ventanas anteriores disjuntas de DivergenceLookback velas, sin incluir la actual. Un mínimo de precio menor con oscilador mayor en ese mínimo es alcista; un máximo mayor con oscilador menor es bajista. Los empates eligen el extremo anterior y se prioriza la divergencia alcista.

Las nuevas entradas requieren posición nula. Con una posición abierta se prioriza la salida. Una orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente bloquea otra solicitud.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`CooldownBars`

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = StopLossPercent %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2m` |
| `RsiPeriod` | `14` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Código fuente

[C#](CS/KeltnerWithRsiDivergenceStrategy.cs) | [Python](PY/keltner_rsi_divergence_strategy.py)
