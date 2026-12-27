# Estrategia Arpeet MACD

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia Arpeet MACD opera cruces de MACD con un filtro de línea cero. Una señal larga aparece cuando la línea MACD cruza por encima de la línea de señal mientras permanece por debajo de cero. Una señal corta ocurre cuando el MACD cruza por debajo de la línea de señal por encima de cero.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
MACD := EMA(FastLength)-EMA(SlowLength)
signal := EMA(MACD,SignalLength)
L := cross_up(MACD,signal) && MACD<0
S := cross_down(MACD,signal) && MACD>0
opposite_signal => reverse_full_position_or_flat_during_cooldown
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 min |
| FastLength | 12 |
| SlowLength | 26 |
| SignalLength | 9 |
| CooldownBars | 350 |

## Código fuente

- [C#](CS/ArpeetMacdStrategy.cs)
- [Python](PY/arpeet_macd_strategy.py)
