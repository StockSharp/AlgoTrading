# Líneas de Tendencia Basadas en ATR

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia que construye líneas de tendencia basadas en ATR desde puntos pivote y opera sus rupturas.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
pivot_confirmation := PivotLength left_bars + PivotLength right_bars
slope := ATR[pivot]*AtrPercent/LookbackLength
resistance[t] := pivot_high-slope*(t-pivot_index)
support[t] := pivot_low+slope*(t-pivot_index)
L := cross_up(C,resistance) && t>confirmation_bar
S := cross_down(C,support) && t>confirmation_bar
opposite_breakout => reverse_full_position
IsWicksEnabled=false => pivot_extremes=max/min(O,C)
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 min |
| LookbackLength | 30 |
| AtrPercent | 1 |
| CooldownBars | 350 |
| IsWicksEnabled | true |
| PivotLength | 3 |

## Código fuente

- [C#](CS/AtrBasedTrendlinesStrategy.cs)
- [Python](PY/atr_based_trendlines_strategy.py)
