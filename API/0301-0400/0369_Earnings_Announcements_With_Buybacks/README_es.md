# Anuncios de Resultados con Recompras de Acciones

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
L: EventDate - DaysBefore <= date <= EventDate AND BuybackActive == 1
X_L: date >= EventDate + DaysAfter
```

EarningsCalendarFile es obligatorio: PublishedAt en UTC .NET O, EventDate en yyyy-MM-dd, BuybackActive 0 o 1. Se usa la última actualización publicada hasta el cierre real. Los plazos cuentan lunes–viernes. Se entra una vez por evento con Volume; la salida programada liquida toda la posición y las órdenes pendientes evitan duplicados. No hay ciclos sintéticos ni recompra deducida de precios.

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `DaysBefore` | `5` |
| `DaysAfter` | `1` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — Ruta obligatoria |

## Datos y ejecución

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementsWithBuybacksStrategy.cs) · [Python](PY/earnings_announcements_with_buybacks_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
