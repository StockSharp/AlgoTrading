# VWAP Stochastic Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
p=cumulative VWAP((H+L+C)/3,V); a=ADX(AdxPeriod)
Kraw=100*(C-lowest(L,StochPeriod))/(highest(H,StochPeriod)-lowest(L,StochPeriod))
K=SMA(Kraw,KPeriod); D=SMA(K,DPeriod)
div=divergence(H,L,K,DivergenceLookback)

L_entry: a >= AdxThreshold AND div > 0 AND C < p
S_entry: a >= AdxThreshold AND div < 0 AND C > p
X_L: C >= p OR a < AdxExitThreshold OR K >= 80
X_S: C <= p OR a < AdxExitThreshold OR K <= 20
```

La divergencia compara dos ventanas anteriores disjuntas de DivergenceLookback velas, sin incluir la actual. Un mínimo de precio menor con oscilador mayor en ese mínimo es alcista; un máximo mayor con oscilador menor es bajista. Los empates eligen el extremo anterior y se prioriza la divergencia alcista.

VWAP acumula precio típico × volumen desde el arranque, sin reinicio diario. Con volumen acumulado cero no se forma un valor.

Las ventanas de suavizado K y D deben formarse antes de operar.

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

Tras una orden de señal, SignalCooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`SignalCooldownBars`

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = 2 %
TP = 2 %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `AdxExitThreshold` | `20m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `4` |
| `StochPeriod` | `14` |
| `KPeriod` | `3` |
| `DPeriod` | `3` |
| `DivergenceLookback` | `5` |

## Código fuente

[C#](CS/VwapAdxTrendStrategy.cs) | [Python](PY/vwap_adx_trend_strategy.py)
