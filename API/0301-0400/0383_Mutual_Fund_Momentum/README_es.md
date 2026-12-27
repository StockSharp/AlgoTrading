# Estrategia de Momentum de Fondos Mutuos

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

Capital se reparte por igual entre los líderes elegidos y las demás posiciones pasan a cero. Solo largos; el nuevo ranking programado sustituye la cartera anterior, sin stop ni objetivo separados.

Trimestral: primera decisión válida de enero–marzo, abril–junio, julio–septiembre u octubre–diciembre.

```text
score = C_d / C_d[-MomentumPeriod] - 1; selected = top(1, score)
```

Todos los instrumentos distintos necesitan velas terminadas con la misma apertura. C_d es el último cierre de una fecha UTC anterior; se excluye el día actual de las puntuaciones históricas. Los empates se resuelven por ID. Capital es un presupuesto bruto fijo en la moneda común; MinTradeUsd requiere precios compatibles con USD. Se redondea al paso nativo; ajustes pequeños se omiten, la liquidación completa evita el mínimo y las ventas preceden a las compras. Se contabilizan ejecuciones reales y todas las órdenes pendientes.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `MomentumPeriod` | `32` |
| `CandleType` | `4 h` |
| `Universe` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Datos y ejecución

[C#](CS/MutualFundMomentumStrategy.cs) · [Python](PY/mutual_fund_momentum_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
