# Estrategia de Estructura de Plazos en Materias Primas

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

El rebalanceo es mensual con velas terminadas sincronizadas. Se reevalúan las curvas inmediatamente cuando cambia el signo del carry de una posición o llega su ventana RollDays; una curva sustituta válida puede recibir la asignación liberada.

```text
Curves = ["frontId|deferredId", ...]; expiry_deferred > expiry_front
carry = log(price_front / price_deferred) * 365 / (expiry_deferred - expiry_front).TotalDays
L: K highest positive carry; S: K lowest negative carry; traded instruments = front contracts
budget_per_leg = Capital / (2 * K)
X: candle_date >= expiry_front.Date - RollDays; rollover requires another configured eligible curve
```

Todos los instrumentos distintos necesitan velas terminadas con la misma apertura. C_d es el último cierre de una fecha UTC anterior; se excluye el día actual de las puntuaciones históricas. Los empates se resuelven por ID. Capital es un presupuesto bruto fijo en la moneda común; MinTradeUsd requiere precios compatibles con USD. Se redondea al paso nativo; ajustes pequeños se omiten, la liquidación completa evita el mínimo y las ventas preceden a las compras. Se contabilizan ejecuciones reales y todas las órdenes pendientes.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `CandleType` | `30 min` |
| `Curves` | `[]` |
| `K` | `1` |
| `RollDays` | `5` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Datos y ejecución

[C#](CS/TermStructureCommoditiesStrategy.cs) · [Python](PY/term_structure_commodities_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
