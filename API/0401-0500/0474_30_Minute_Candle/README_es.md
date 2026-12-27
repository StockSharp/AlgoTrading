# Estrategia de Vela de 30 Minutos

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Este enfoque compara el precio de apertura de la vela actual de 30 minutos con el cierre de la vela anterior.
Si una nueva vela abre por encima del cierre anterior, se abre una posición larga.
Cuando ya se está largo y la siguiente vela abre por debajo del cierre anterior, la estrategia se invierte a una posición corta.
Todas las posiciones abiertas se cierran un minuto antes de que termine la vela actual.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
decision := first_available_minute(new_window)
L := O>previous_complete_window.C && position<=0
S := O<previous_complete_window.C && position>0
required_inputs := {CandleType, 1_minute}
deadline := window.end-CloseBefore
current_market_time>=deadline => target=0
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

La regla publicada permite el corto solo si existe un largo. Tras la liquidación puntual antes del cierre, un salto bajista no abre un corto desde una cuenta plana.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| CloseBefore | 1 min |

## Código fuente

- [C#](CS/ThirtyMinuteCandleStrategy.cs)
- [Python](PY/thirty_minute_candle_strategy.py)
