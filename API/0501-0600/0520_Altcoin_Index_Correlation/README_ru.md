# Стратегия корреляции с индексом альткоинов

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия сравнивает тренды EMA торгуемого инструмента и выбранного индекса. Длинные позиции открываются, когда быстрые EMA выше медленных по обоим инструментам; короткие — когда ниже. Можно инвертировать логику или полностью игнорировать индекс.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
main := sign(main_fast_EMA-main_slow_EMA)
index := sign(index_fast_EMA-index_slow_EMA)*(IsInverseSignal ? -1 : 1)
IsIndexReferenceSkipped => index=main
L/S := main=index && main!=0
required := formed_inputs && (skip || main.OpenTime=index.OpenTime)
opposite_synchronized_signal => reverse_full_position
missing_or_stale_reference => no_signal
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

Задайте IndexSecurity либо явно включите IsIndexReferenceSkipped. У обоих инструментов должны быть сформированные свечи с одинаковым временем открытия.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| FastEmaLength | 47 |
| SlowEmaLength | 50 |
| IndexFastEmaLength | 47 |
| IndexSlowEmaLength | 50 |
| CandleType | 5 min |
| IsIndexReferenceSkipped | false |
| IsInverseSignal | false |
| IndexSecurity | null |

## Исходный код

- [C#](CS/AltcoinIndexCorrelationStrategy.cs)
- [Python](PY/altcoin_index_correlation_strategy.py)
