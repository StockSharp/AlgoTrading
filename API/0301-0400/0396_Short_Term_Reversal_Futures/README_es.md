# Estrategia de Reversión a Corto Plazo en Futuros

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

Se compran las K puntuaciones mayores y se venden cortas las K menores, con Capital/(2K) por posición. Los grupos no se solapan; todos los empates producen objetivo nulo.

Por defecto las posiciones se mantienen hasta el siguiente reajuste. Un `StopMultiplier` positivo activa un stop por posición. La distancia es el multiplicador por la media de los cambios absolutos entre cierres diarios durante los últimos `LookbackPeriod` intervalos completos. Si la vela cierra en contra de la posición a esa distancia o más del precio medio de ejecución, solo esa posición se cierra a mercado hasta la próxima clasificación. Un multiplicador o una distancia de cero desactiva el stop.

Diaria; las señales solo usan cierres de fechas anteriores.

```text
score = -(C_d / C_d[-LookbackPeriod] - 1); L = top(K, score); S = bottom(K, score)
```

Todos los instrumentos distintos necesitan velas terminadas con la misma apertura. C_d es el último cierre de una fecha UTC anterior; se excluye el día actual de las puntuaciones históricas. Los empates se resuelven por ID. Capital es un presupuesto bruto fijo en la moneda común; MinTradeUsd requiere precios compatibles con USD. Se redondea al paso nativo; ajustes pequeños se omiten, la liquidación completa evita el mínimo y las ventas preceden a las compras. Se contabilizan ejecuciones reales y todas las órdenes pendientes.

`C_d[-n]` es el cierre de n sesiones antes de `C_d`. Un contrato de futuros lineal vale el precio actual multiplicado por `Security.Multiplier` (1 si falta). Se divide el presupuesto de cada posición por ese valor y se redondea hacia abajo al paso de volumen. `MinTradeUsd` usa el mismo multiplicador.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `LookbackPeriod` | `5` |
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |
| `StopMultiplier` | `0` |

## Datos y ejecución

[C#](CS/ShortTermReversalFuturesStrategy.cs) · [Python](PY/short_term_reversal_futures_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
