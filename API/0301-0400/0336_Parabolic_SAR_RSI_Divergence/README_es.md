# Parabolic SAR RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
s=SAR(SarAccelerationFactor,SarMaxAccelerationFactor); r=RSI(RsiPeriod)
div=divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C > s AND r < RsiOverbought
S_entry: div < 0 AND C < s AND r > RsiOversold
X_L: C < s OR r >= RsiOverbought
X_S: C > s OR r <= RsiOversold
```

La divergencia compara dos ventanas anteriores disjuntas de DivergenceLookback velas, sin incluir la actual. Un mínimo de precio menor con oscilador mayor en ese mínimo es alcista; un máximo mayor con oscilador menor es bajista. Los empates eligen el extremo anterior y se prioriza la divergencia alcista.

Una entrada contraria válida revierte toda la posición ejecutada al objetivo Volume opuesto con una sola orden de mercado. En otro caso, las reglas indicadas la cierran por completo. Las órdenes pendientes bloquean nuevos envíos y se exige permiso de negociación.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`CooldownBars`

La protección nativa local usa precios reales ejecutados, vigila bid/ask y cierra toda la posición a mercado. SL y TP se expresan abajo en porcentajes; sin TP no hay objetivo de beneficio.

```text
SL = 1 %
TP = 2 %
```

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `SarAccelerationFactor` | `0.02m` |
| `SarMaxAccelerationFactor` | `0.2m` |
| `RsiPeriod` | `14` |
| `RsiOversold` | `30m` |
| `RsiOverbought` | `70m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Código fuente

[C#](CS/ParabolicSarRsiDivergenceStrategy.cs) | [Python](PY/parabolic_sar_rsi_divergence_strategy.py)
