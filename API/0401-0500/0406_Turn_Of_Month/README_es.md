# Estrategia de Cambio de Mes

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
L: remaining_weekdays_in_month <= DaysPrior OR weekday_number_in_month <= DaysAfter
X_L: outside_window; CooldownBars blocks fresh entries only
```

Todos los instrumentos distintos necesitan velas terminadas con la misma apertura. C_d es el último cierre de una fecha UTC anterior; se excluye el día actual de las puntuaciones históricas. Los empates se resuelven por ID. Capital es un presupuesto bruto fijo en la moneda común; MinTradeUsd requiere precios compatibles con USD. Se redondea al paso nativo; ajustes pequeños se omiten, la liquidación completa evita el mínimo y las ventas preceden a las compras. Se contabilizan ejecuciones reales y todas las órdenes pendientes.

Las fechas UTC usan lunes–viernes sin fuente de festivos bursátiles. Se ejecuta en la primera vela terminada disponible del intervalo; una vela diaria no permite operar retrospectivamente a su apertura. Se mantiene la cantidad inicial y se liquida toda la posición fuera del intervalo. El tamaño usa Capital y lotes nativos, sin stop ni objetivo separados.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `DaysPrior` | `2` |
| `DaysAfter` | `4` |
| `CooldownBars` | `10` |
| `CandleType` | `30 min` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Datos y ejecución

[C#](CS/TurnOfMonthStrategy.cs) · [Python](PY/turn_of_month_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
