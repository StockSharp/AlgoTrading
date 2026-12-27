# Estrategia de Número Retroactivo de Barras

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

AnchorTime debe estar en UTC; DateTime.MinValue toma la hora de inicio.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
anchor := AnchorTime=DateTime.MinValue ? startup_UTC : AnchorTime
inside := OpenTime in [anchor-BarCount*CandleType,anchor]
target := inside ? Volume : 0
!inside => target=0
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 min |
| BarCount | 50 |
| AnchorTime | DateTime.MinValue |

## Código fuente

- [C#](CS/BackwardNumberOfBarsStrategy.cs)
- [Python](PY/backward_number_of_bars_strategy.py)
