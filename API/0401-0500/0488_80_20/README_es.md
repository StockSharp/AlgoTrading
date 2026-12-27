# Estrategia 80-20

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia detecta velas donde el precio cierra en el 20% superior o inferior de la sesión. Una señal alcista ocurre cuando el cierre está dentro del quinto superior y la apertura está dentro del quinto inferior del rango. Una señal bajista ocurre cuando la apertura está dentro del quinto superior y el cierre está dentro del quinto inferior. El enfoque busca capturar reversiones rápidas desde cierres extremos de vela.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := O<=L+(H-L)*RangePercent && C>=H-(H-L)*RangePercent
S := O>=H-(H-L)*RangePercent && C<=L+(H-L)*RangePercent
H=L => no_signal
opposite_signal => reverse_full_position
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 30 min |
| RangePercent | 0.2 |
| CooldownBars | 10 |

## Código fuente

- [C#](CS/EightyTwentyStrategy.cs)
- [Python](PY/eighty_twenty_strategy.py)
