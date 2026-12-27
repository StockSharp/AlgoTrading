# Combinación de Retrocesos Automáticos Fibonacci y Gann Fan

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia analítica no envía órdenes; publica y registra FibonacciLevels y GannLevels.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
orders := 0
swing_high/low := newest_observed_rolling_extreme(ChannelLength)
FibonacciLevels := last_swing-swing_range*{0,0.236,0.382,0.5,0.618,0.786,1}
slope := swing_range/observed_bars_between_swings
GannLevels := last_swing+slope*{1/8,1/4,1/3,1/2,1,2,3,4,8}*(elapsed_bars+1)
outputs := public_readonly_levels + log
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 min |
| ChannelLength | 20 |

## Código fuente

- [C#](CS/AutoFiboGannFanRetracementsStrategy.cs)
- [Python](PY/auto_fibo_gann_fan_retracements_strategy.py)
