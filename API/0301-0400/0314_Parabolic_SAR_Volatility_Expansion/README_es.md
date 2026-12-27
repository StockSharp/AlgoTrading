# Parabolic SAR Volatility Expansion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Deben formarse todos los indicadores y ventanas estadísticas secundarias. SMA y SD incluyen la muestra actual; SD es la desviación estándar poblacional. Se ignoran velas repetidas o antiguas.

```text
s = SAR(SarAf,SarMaxAf); a = ATR(AtrPeriod)
active = a >= SMA(a,AtrPeriod)+VolatilityExpansionFactor*SD(a,AtrPeriod)

L_entry: active AND C > s
S_entry: active AND C < s
X_L: C <= s OR NOT active
X_S: C >= s OR NOT active
```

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
| `SarAf` | `0.02m` |
| `SarMaxAf` | `0.2m` |
| `AtrPeriod` | `14` |
| `VolatilityExpansionFactor` | `2m` |
| `CooldownBars` | `84` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código fuente

[C#](CS/ParabolicSarWithVolatilityExpansionStrategy.cs) | [Python](PY/parabolic_sar_volatility_expansion_strategy.py)
