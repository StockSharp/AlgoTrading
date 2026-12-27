# Стратегия Correlation Matrix Heatmap

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Рассчитывает и выводит в журнал корреляции от одного до семи выбранных инструментов после сглаживания закрытий. GetCorrelation и GetTimeCorrelation возвращают матрицу и корреляции с временем UTC по синхронным отсчётам. Модуль не создаёт торговых заявок.

## Правила расчёта и исполнения

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
smoothed[security] = SMA(own_finished_closes, SmoothingLength)
sample_only_when_every_selected_security_has_the_same_finished_UTC_open_time
GetCorrelation(i, j) = Pearson(last_CorrelationLength_common_smoothed_samples[i,j])
GetTimeCorrelation(i) = Pearson(actual_elapsed_UTC_seconds, common_smoothed_samples[i])
before_first_complete_formed_window -> null
partial_or_missing_new_timestamp -> keep_previous_snapshot
constant_column_in_current_window -> null
orders = none
```

Результаты обновляются только новыми завершёнными свечами. Незавершённые, повторные и более старые входные данные сохраняют прежнее состояние. C# и Python выполняют одинаковые расчёты; модуль не регистрирует торговых заявок.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `Securities` | `[]` |
| `SmoothingLength` | `5` |
| `CorrelationLength` | `20` |
| `CandleType` | `00:01:00` |
