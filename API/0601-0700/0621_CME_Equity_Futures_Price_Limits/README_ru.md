# Лимиты цен фьючерсов CME на акции

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия вычисляет дневные уровни лимитов цен для фьючерсов CME на акции. В указанное время фиксируется опорная цена, от которой рассчитываются уровни лимита вверх/вниз (+/-5%) и уровни -7%, -13% и -20%. Результаты выводятся в лог.

## Правила расчёта и исполнения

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

Результаты обновляются только новыми завершёнными свечами. Незавершённые, повторные и более старые входные данные сохраняют прежнее состояние. C# и Python выполняют одинаковые расчёты; модуль не регистрирует торговых заявок.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `ManualReference` | `0` |
| `ShowLimitDownLevels` | `true` |
| `OffsetHour` | `0` |
| `CandleType` | `00:01:00` |
