# Стратегия классического "голого" арбитража Z-Score

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует спредом между двумя активами с использованием Z-Score. Когда z-оценка спреда поднимается выше положительного порога, стратегия продаёт первый актив и покупает второй. Когда z-оценка опускается ниже отрицательного порога, стратегия покупает первый актив и продаёт второй. Позиции закрываются, когда z-оценка возвращается к нулю.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
require SecondSecurity != null && SecondSecurity.Id != Security.Id
sample = primary_close - secondary_close
accept_only_finished_samples_with_identical_UTC_open_times
z = (sample - SMA(sample, LookbackPeriod)) / population_STD(sample, LookbackPeriod)
population_STD == 0 -> z = 0
flat && z > ZScoreThreshold -> targets = (-Volume, +Volume)
flat && z < -ZScoreThreshold -> targets = (+Volume, -Volume)
long_primary && z >= 0 -> targets = (0, 0)
short_primary && z <= 0 -> targets = (0, 0)
each_leg_order = target[leg] - actual_own_filled_position[leg]
wait_until_both_previous_orders_finish
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `LookbackPeriod` | `20` |
| `ZScoreThreshold` | `2` |
| `SecondSecurity` | `null` |
| `CandleType` | `00:01:00` |
