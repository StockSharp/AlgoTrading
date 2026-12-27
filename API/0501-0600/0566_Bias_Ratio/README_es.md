# Estrategia de Ratio de Bias

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia de Ratio de Bias opera rupturas basadas en la desviación del precio respecto a medias móviles de largo plazo. Compara el precio de cierre con una media móvil exponencial (EMA) y una media móvil simple (SMA). Se abre una posición larga cuando el precio supera la EMA en un ratio especificado, y una posición corta cuando el precio cae por debajo de la SMA en el mismo ratio.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := C/EMA(MaPeriod)>=1+BiasThreshold
S := C/SMA(MaPeriod)<=1-BiasThreshold
BiasThreshold := raw_ratio
opposite_signal => reverse_full_position
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 min |
| MaPeriod | 200 |
| BiasThreshold | 0.025 |

## Código fuente

- [C#](CS/BiasRatioStrategy.cs)
- [Python](PY/bias_ratio_strategy.py)
