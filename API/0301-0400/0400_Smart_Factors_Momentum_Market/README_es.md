# Estrategia de Factores Inteligentes y Momentum de Mercado

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

Capital se reparte por igual entre los líderes elegidos y las demás posiciones pasan a cero. Solo largos; el nuevo ranking programado sustituye la cartera anterior, sin stop ni objetivo separados.

Diaria; las señales solo usan cierres de fechas anteriores.

```text
market_momentum = C_d(Security) / C_d(Security)[-SlowPeriod] - 1
factor_momentum = mean(C_d(factor) / C_d(factor)[-FastPeriod] - 1 for factor in FactorUniverse)
L(Security): market_momentum > 0 AND factor_momentum > 0; X_L otherwise
Security target = floor(Capital / current_price / VolumeStep) * VolumeStep; FactorUniverse targets = 0
```

Todos los instrumentos distintos necesitan velas terminadas con la misma apertura. C_d es el último cierre de una fecha UTC anterior; se excluye el día actual de las puntuaciones históricas. Los empates se resuelven por ID. Capital es un presupuesto bruto fijo en la moneda común; MinTradeUsd requiere precios compatibles con USD. Se redondea al paso nativo; ajustes pequeños se omiten, la liquidación completa evita el mínimo y las ventas preceden a las compras. Se contabilizan ejecuciones reales y todas las órdenes pendientes.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `FastPeriod` | `8` |
| `SlowPeriod` | `24` |
| `CandleType` | `5 min` |
| `FactorUniverse` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Datos y ejecución

[C#](CS/SmartFactorsMomentumMarketStrategy.cs) · [Python](PY/smart_factors_momentum_market_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
