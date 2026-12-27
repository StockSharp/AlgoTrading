# Estrategia 3x Supertrend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia **3x Supertrend** utiliza tres bandas basadas en ATR con diferentes períodos y multiplicadores.
Se abre una posición larga cuando el precio sube por encima de las tres bandas y la banda rápida cambia a
tendencia alcista. La operación se cierra cuando el precio cae por debajo de todas las bandas, señalando la pérdida de impulso alcista.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := SuperTrend_1 changes bearish->bullish && C>ST_1 && C>ST_2 && C>ST_3
S := false
X_L := C<ST_1 && C<ST_2 && C<ST_3
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| AtrPeriod1 | 11 |
| Factor1 | 1 |
| AtrPeriod2 | 12 |
| Factor2 | 2 |
| AtrPeriod3 | 13 |
| Factor3 | 3 |
| CooldownBars | 10 |

## Código fuente

- [C#](CS/TripleSupertrendStrategy.cs)
- [Python](PY/triple_supertrend_strategy.py)
