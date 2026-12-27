# Estrategia de Trading en Pares de Acciones

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
Pairs = ["firstId|secondId", ...]; empty Pairs => Security + Security2Id; pairs must not share instruments
ratio = price_1 / price_2; z = (ratio - SMA(ratio, WindowLength)) / SD_population(ratio, WindowLength)
z <= -EntryThreshold => L1 + S2; z >= EntryThreshold => S1 + L2
X_pair: long_ratio AND z >= -ExitThreshold; short_ratio AND z <= ExitThreshold
X_pair: sum(position_i * (price_i - actual_average_entry_i)) <= -sum(abs(position_i) * actual_average_entry_i) * StopLoss / 100
budget_per_leg = Capital / (2 * count(Pairs)); each pair keeps independent ratio/cooldown state
```

Todos los instrumentos distintos necesitan velas terminadas con la misma apertura. C_d es el último cierre de una fecha UTC anterior; se excluye el día actual de las puntuaciones históricas. Los empates se resuelven por ID. Capital es un presupuesto bruto fijo en la moneda común; MinTradeUsd requiere precios compatibles con USD. Se redondea al paso nativo; ajustes pequeños se omiten, la liquidación completa evita el mínimo y las ventas preceden a las compras. Se contabilizan ejecuciones reales y todas las órdenes pendientes.

Tras una orden de señal, CooldownBars bloquea nuevas entradas durante ese número de muestras formadas posteriores. Las salidas por señal y la protección nativa siguen activas.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `Security2Id` | `TONUSDT@BNBFT` |
| `WindowLength` | `20` |
| `EntryThreshold` | `1.2` |
| `ExitThreshold` | `0.3` |
| `CooldownBars` | `6` |
| `StopLoss` | `3` |
| `CandleType` | `4 h` |
| `Pairs` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Datos y ejecución

[C#](CS/PairsTradingStocksStrategy.cs) · [Python](PY/pairs_trading_stocks_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
