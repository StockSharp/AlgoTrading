# Earnings Trading — Стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Два явно заданных расписания отчётности UTC дают по одному входу на первой доступной свече внутри окна дат входа/выхода. На первой доступной свече в дату выхода или после неё выход приоритетен. MaxValue означает незаданный интервал; даты отчётности не выдумываются.

### Правила и формулы

Формулы явно определяют отсутствовавшие в исходном описании детали: подтверждение экстремумов, состав фильтров, объём и приоритет выхода.

```text
entry_i = !previouslyEntered_i && EntryDate_i.Date<=OpenTime.Date<ExitDate_i.Date
exit_i = held slot i && OpenTime.Date>=ExitDate_i.Date
EntryDate_i.Date < ExitDate_i.Date; configured dates must be UTC
Direction = Long | Short; exit has priority; each configured slot enters at most once
```

C# и Python используют приведённые правила на завершённых свечах. `C/O/H/L/V` — закрытие/открытие/максимум/минимум/объём; `A` — фактическая средняя цена исполнения входа. Для пересечений нужно предыдущее принятое наблюдение. Сигнальная заявка доводит фактическую позицию до полного целевого объёма. Защита проверяется по завершённому закрытию и отправляет рыночную заявку; исполнение ровно на уровне не гарантируется. Выход приоритетен. Даты и часы сессии заданы в UTC, сессия определяется по OpenTime свечи. Проценты задаются в процентных единицах (`1 = 1%`).

### Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 d` |
| `EntryDate1` | `DateTime.MaxValue` |
| `ExitDate1` | `DateTime.MaxValue` |
| `EntryDate2` | `DateTime.MaxValue` |
| `ExitDate2` | `DateTime.MaxValue` |
| `Direction` | `Long` |
