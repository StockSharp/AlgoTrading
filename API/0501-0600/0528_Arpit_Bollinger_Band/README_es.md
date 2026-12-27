# Estrategia Arpit Bollinger Band

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia de ruptura de Bollinger Band que espera un cierre fuera de las bandas hace dos velas y entra cuando el precio rompe el extremo de esa barra.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
BB := EMA(C,BollingerLength) +/- population_std*BollingerMultiplier
L := position=0 && C[-2]<BB.lower[-2] && H>H[-2]
S := position=0 && C[-2]>BB.upper[-2] && L<L[-2]
buffer := entry_candle_range*StopBufferPercent/100
long_stop := entry_low-buffer; short_stop := entry_high+buffer
take := E +/- abs(E-stop)*RewardRatio
stop_or_take => target=0
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 min |
| BollingerLength | 20 |
| BollingerMultiplier | 1.5 |
| CooldownBars | 350 |
| StopBufferPercent | 5 |
| RewardRatio | 2 |

## Código fuente

- [C#](CS/ArpitBollingerBandStrategy.cs)
- [Python](PY/arpit_bollinger_band_strategy.py)
