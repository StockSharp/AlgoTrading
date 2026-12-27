# Estrategia del Ciclo de 12 Meses

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

Se compran las K puntuaciones mayores y se venden cortas las K menores, con (Capital × Leverage)/(2K) por posición. Los grupos no se solapan; todos los empates producen objetivo nulo. Se mantiene hasta la próxima decisión programada, sin stops ni objetivos ocultos.

Mensual, en la primera vela terminada sincronizada elegible.

```text
m = current_calendar_month - 12 months
score = month_close[m] / month_close[m-1] - 1
K = max(1, floor(count(Universe) / Quantiles)); gross_budget = Capital * Leverage
```

Todos los instrumentos distintos necesitan velas terminadas con la misma apertura. C_d es el último cierre de una fecha UTC anterior; se excluye el día actual de las puntuaciones históricas. Los empates se resuelven por ID. Capital es un presupuesto bruto fijo en la moneda común; MinTradeUsd requiere precios compatibles con USD. Se redondea al paso nativo; ajustes pequeños se omiten, la liquidación completa evita el mínimo y las ventas preceden a las compras. Se contabilizan ejecuciones reales y todas las órdenes pendientes.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `CandleType` | `4 h` |
| `Universe` | `[]` |
| `Quantiles` | `10` |
| `Leverage` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Datos y ejecución

[C#](CS/Month12CycleStrategy.cs) · [Python](PY/month12_cycle_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
