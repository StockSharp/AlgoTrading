# Estrategia de Buffer de 200 SMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia de Buffer de 200 SMA opera basándose en la distancia del precio respecto a una media móvil simple de largo plazo. Compra cuando el cierre sube un cierto porcentaje por encima de la SMA y sale cuando el precio cae un porcentaje definido por debajo de ella. El enfoque busca capturar el momentum a largo plazo permitiendo un búfer alrededor de la media móvil.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := C > SMA(SmaLength)*(1+EntryPercent/100)
S := false
X_L := C < SMA(SmaLength)*(1-ExitPercent/100)
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| SmaLength | 200 |
| EntryPercent | 5 |
| ExitPercent | 3 |
| CooldownBars | 10 |

## Código fuente

- [C#](CS/SmaBufferStrategy.cs)
- [Python](PY/sma_buffer_strategy.py)
