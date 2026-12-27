# Estrategia de Límites de Precio de Futuros de Acciones CME

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia calcula los niveles de límite de precio diarios para futuros de acciones CME. Captura un precio de referencia a una hora especificada y calcula los límites al alza/baja (+/-5%), así como los niveles de límite a la baja de -7%, -13% y -20%. Los resultados se registran en el log para su monitoreo.

## Reglas de cálculo y ejecución

```text
new_UTC_date -> clear_reference
ManualReference > 0 -> reference = ManualReference
otherwise first_finished_candle_at_or_after_OffsetHour_UTC -> reference = close
freeze_reference_for_the_UTC_day
LimitUp5 = reference * 1.05; LimitDown5 = reference * 0.95
if ShowLimitDownLevels:
    LimitDown7 = reference * 0.93
    LimitDown13 = reference * 0.87
    LimitDown20 = reference * 0.80
orders = none
```

Solo velas nuevas terminadas actualizan resultados. Entradas incompletas, repetidas o anteriores conservan el estado. C# y Python calculan igual; el módulo no registra órdenes de negociación.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `ManualReference` | `0` |
| `ShowLimitDownLevels` | `true` |
| `OffsetHour` | `0` |
| `CandleType` | `00:01:00` |
