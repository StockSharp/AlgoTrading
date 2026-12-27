# Estrategia Alligator + MA Trend Catcher

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia combina el Alligator de Bill Williams con una EMA de 200 períodos como filtro de tendencia. Se abre una posición larga cuando el precio está por encima de la línea de tendencia y las líneas del Alligator (labios, dientes, mandíbula) están alineadas hacia arriba. Se abre una posición corta cuando el precio está por debajo de la línea de tendencia y las líneas del Alligator están alineadas hacia abajo. Las posiciones se cierran cuando ocurre la alineación contraria.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
median := (H+L)/2
jaw/teeth/lips := shifted_SMMA(median, respective_length, respective_shift)
L := lips>teeth>jaw && C>EMA(TrendlineLength)
S := lips<teeth<jaw && C<EMA(TrendlineLength)
X_L := lips<teeth<jaw
X_S := lips>teeth>jaw
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| JawLength | 13 |
| TeethLength | 8 |
| LipsLength | 5 |
| TrendlineLength | 200 |
| CandleType | 30 min |
| CooldownBars | 30 |
| JawShift | 8 |
| TeethShift | 5 |
| LipsShift | 3 |

## Código fuente

- [C#](CS/AlligatorMaTrendCatcherStrategy.cs)
- [Python](PY/alligator_ma_trend_catcher_strategy.py)
