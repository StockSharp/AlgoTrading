# Estrategia de Ruptura SMC BB

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia combina la ruptura de las Bandas de Bollinger con los cambios de swing de Smart Money Concepts. Se abre una posición cuando el precio cruza la Banda de Bollinger en la dirección de un cambio de estructura de mercado. Opcionalmente, la entrada requiere una vela de momentum con un cuerpo grande. Las posiciones se cierran ante un movimiento de regreso a la banda media o una ruptura más allá de los niveles de bloques de órdenes recientes.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
BB := SMA(C,BbLength) +/- population_std(C,BbLength)*BbWidth
pivot_confirmation := SwingLength left_bars + SwingLength right_bars
structure := cross(C, last_confirmed_swing)
momentum := !IsMomentumFilterEnabled || abs(C-O)/(H-L) >= MomentumBodyPercent
L := cross_up(C,BB.upper) && structure=up && momentum
S := cross_down(C,BB.lower) && structure=down && momentum
bull_block := low(last_bear_candle_before_structure_break)
bear_block := high(last_bull_candle_before_structure_break)
X_L := C < BB.middle || C < bull_block
X_S := C > BB.middle || C > bear_block
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| BbLength | 34 |
| BbWidth | 2 |
| MomentumBodyPercent | 0.5 |
| CooldownBars | 10 |
| SwingLength | 2 |
| IsMomentumFilterEnabled | true |

## Código fuente

- [C#](CS/SmcBbBreakoutStrategy.cs)
- [Python](PY/smc_bb_breakout_strategy.py)
