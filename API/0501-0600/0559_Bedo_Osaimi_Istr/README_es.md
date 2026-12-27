# Estrategia Bedo Osaimi Istr

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Una sencilla estrategia de seguimiento de tendencia que compara medias móviles de los precios de cierre y apertura. Se abre una posición larga cuando la media móvil del cierre cruza por encima de la media móvil de la apertura. La posición se invierte cuando se produce el cruce opuesto.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := cross_up(SMA(C,MaLength),SMA(O,MaLength))
S := cross_down(SMA(C,MaLength),SMA(O,MaLength))
opposite_signal => reverse_full_position
forced_initial_order := false; hidden_percentage_protection := false
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 5 min |
| MaLength | 20 |

## Código fuente

- [C#](CS/BedoOsaimiIstrStrategy.cs)
- [Python](PY/bedo_osaimi_istr_strategy.py)
