# Estrategia de Promediado a la Baja

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia abre una posición cuando el precio se mueve fuera de una banda basada en ATR alrededor del EMA. Si el mercado se mueve en contra de la posición, la estrategia añade a ella usando desviaciones porcentuales escalonadas (DCA). Se toma ganancia cuando el precio vuelve a la entrada promediada más un porcentaje fijo.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := C > EMA(EmaLength) + ATR(AtrLength)*AtrMultiplier
S := C < EMA(EmaLength) - ATR(AtrLength)*AtrMultiplier
X_L := C >= E*(1+TpPercent/100)
X_S := C <= E*(1-TpPercent/100)
DCA_distance[k] := BaseDeviationPercent*StepScale^k/100
DCA_quantity[k] := floor_step(Volume*DcaSizeMultiplier^(k+1))
0 <= k < MaxDcaLevels; anchor := last_actual_fill
initial_quantity := Volume; cooldown_scope := new_cycles
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| EmaLength | 50 |
| AtrLength | 14 |
| AtrMultiplier | 2 |
| TpPercent | 2 |
| CooldownBars | 10 |
| BaseDeviationPercent | 1 |
| StepScale | 1.5 |
| DcaSizeMultiplier | 2 |
| MaxDcaLevels | 3 |

## Código fuente

- [C#](CS/AveragingDownStrategy.cs)
- [Python](PY/averaging_down_strategy.py)
