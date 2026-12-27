# ATR на основе трендовых линий

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия строит трендовые линии на основе ATR от pivot-точек и торгует их пробои.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
pivot_confirmation := PivotLength left_bars + PivotLength right_bars
slope := ATR[pivot]*AtrPercent/LookbackLength
resistance[t] := pivot_high-slope*(t-pivot_index)
support[t] := pivot_low+slope*(t-pivot_index)
L := cross_up(C,resistance) && t>confirmation_bar
S := cross_down(C,support) && t>confirmation_bar
opposite_breakout => reverse_full_position
IsWicksEnabled=false => pivot_extremes=max/min(O,C)
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 1 min |
| LookbackLength | 30 |
| AtrPercent | 1 |
| CooldownBars | 350 |
| IsWicksEnabled | true |
| PivotLength | 3 |

## Исходный код

- [C#](CS/AtrBasedTrendlinesStrategy.cs)
- [Python](PY/atr_based_trendlines_strategy.py)
