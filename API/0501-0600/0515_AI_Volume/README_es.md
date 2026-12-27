# Estrategia AI Volume

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La Estrategia AI Volume busca estallidos repentinos de participación. Un pico de volumen ocurre cuando el volumen actual supera su EMA por un multiplicador dado. Si el pico se alinea con la EMA de precio de 50 períodos y el color de la vela, la estrategia entra en esa dirección. Cada operación se cierra después de un número fijo de barras.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
spike := V>EMA(V,VolumeEmaLength)*VolumeMultiplier
L := position=0 && spike && C>EMA(PriceEmaLength) && C>O
S := position=0 && spike && C<EMA(PriceEmaLength) && C<O
observed_holding_bars>=ExitBars => target=0
opposite_entry_signal_during_holding => hold
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 min |
| PriceEmaLength | 50 |
| VolumeEmaLength | 20 |
| VolumeMultiplier | 2 |
| ExitBars | 5 |
| CooldownBars | 15 |

## Código fuente

- [C#](CS/AiVolumeStrategy.cs)
- [Python](PY/ai_volume_strategy.py)
