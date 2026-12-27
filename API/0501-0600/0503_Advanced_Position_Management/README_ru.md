# Стратегия расширенного управления позицией

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия входит по пересечению EMA и управляет позицией через три уровня take-profit и опциональный трейлинг-стоп.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
position=0 && cross_up(EMA(FastLength),EMA(SlowLength)) => target=Volume
position=0 && cross_down(EMA(FastLength),EMA(SlowLength)) => target=-Volume
Q := initial_quantity
q1 := floor_step(Q*FirstExitFraction); q2 := floor_step(Q*SecondExitFraction)
TP1 => remaining=Q-q1
TP2 => remaining=Q-q1-q2
TP3 || stop_loss || optional_trailing => remaining=0
E := actual_average_entry
order_quantity := floor_step(min(abs(target-position),MaxVolume))
next_chunk_requires := terminal_order && recorded_fills>=order.Volume-order.Balance
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

Ступени прибыли относятся к исходной целевой позиции. Каждая заявка соблюдает MaxVolume; после терминального частичного исполнения сохраняются оставшаяся цель и защита.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| FastLength | 10 |
| SlowLength | 20 |
| TakeProfitPercent | 3 |
| StopLossPercent | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |
| TakeProfit2Percent | 6 |
| TakeProfit3Percent | 9 |
| FirstExitFraction | 0.3333333333333333333333333333 |
| SecondExitFraction | 0.3333333333333333333333333333 |
| TrailingPercent | 0 |

## Исходный код

- [C#](CS/AdvancedPositionManagementStrategy.cs)
- [Python](PY/advanced_position_management_strategy.py)
