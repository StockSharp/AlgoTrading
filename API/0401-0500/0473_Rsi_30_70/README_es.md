# Estrategia RSI 30-70

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta sencilla estrategia de momentum utiliza el Índice de Fuerza Relativa (RSI) para identificar zonas de sobrecompra y sobreventa. Cuando el RSI cae por debajo del nivel de sobreventa, se abre una posición larga. La operación se cierra una vez que el RSI sube por encima del umbral de sobrecompra. El sistema opera en un único marco temporal y no toma posiciones cortas.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := RSI(RsiLength)<RsiOversold
S := false
X_L := RSI(RsiLength)>RsiOverbought
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| RsiLength | 14 |
| RsiOverbought | 70 |
| RsiOversold | 30 |
| CooldownBars | 10 |

## Código fuente

- [C#](CS/Rsi3070Strategy.cs)
- [Python](PY/rsi_30_70_strategy.py)
