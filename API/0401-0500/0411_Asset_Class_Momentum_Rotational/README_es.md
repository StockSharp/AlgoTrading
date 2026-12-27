# Estrategia Rotacional de Momentum por Clase de Activo

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

Capital se reparte por igual entre los líderes elegidos y las demás posiciones pasan a cero. Solo largos; el nuevo ranking programado sustituye la cartera anterior, sin stop ni objetivo separados.

Mensual, en la primera vela terminada sincronizada elegible.

```text
score = C_d / C_d[-RocLength] - 1; eligible: score > 0 AND C_d > SMA(C_d, SmaPeriod)
selected = top(TopN, eligible); empty_selection => cash
```

Todos los instrumentos distintos necesitan velas terminadas con la misma apertura. C_d es el último cierre de una fecha UTC anterior; se excluye el día actual de las puntuaciones históricas. Los empates se resuelven por ID. Capital es un presupuesto bruto fijo en la moneda común; MinTradeUsd requiere precios compatibles con USD. Se redondea al paso nativo; ajustes pequeños se omiten, la liquidación completa evita el mínimo y las ventas preceden a las compras. Se contabilizan ejecuciones reales y todas las órdenes pendientes.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `RocLength` | `14` |
| `SmaPeriod` | `30` |
| `CandleType` | `15 min` |
| `Universe` | `[]` |
| `TopN` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Datos y ejecución

[C#](CS/AssetClassMomentumRotationalStrategy.cs) · [Python](PY/asset_class_momentum_rotational_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
