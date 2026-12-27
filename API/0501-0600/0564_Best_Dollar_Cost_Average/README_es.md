# Estrategia de Promedio de Costo en Dólares Óptimo

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia acumula una posición invirtiendo una cantidad fija de capital a intervalos regulares entre fechas de inicio y fin definidas por el usuario. Cada compra se realiza al precio de cierre del marco temporal seleccionado independientemente del precio, implementando un enfoque clásico de promedio de costo en dólares.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
period := Daily | ISO_Monday_Weekly | Calendar_Monthly
StartDate<=UTC_date<=EndDate && not_bought(period) => buy floor_step(AmountPerPeriod/C)
hold_accumulated_position := true
automatic_sell := false
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

El rango predeterminado es histórico. Ajuste StartDate y EndDate para otro período; las compras siguen el calendario y se mantienen.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 5 min |
| AmountPerPeriod | 100 |
| Interval | "Weekly" |
| StartDate | new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc) |
| EndDate | new DateTime(2020, 1, 28, 0, 0, 0, DateTimeKind.Utc) |

## Código fuente

- [C#](CS/BestDollarCostAverageStrategy.cs)
- [Python](PY/best_dollar_cost_average_strategy.py)
