# Стратегия Anands

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Дневной уклон сравнивает вчерашнее закрытие с диапазоном предшествующего завершённого дня. Выход закрытия за максимум или минимум того же дня математически невозможен.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
bias := yesterday.C>preceding_day.H ? +1 : yesterday.C<preceding_day.L ? -1 : 0
L := bias=+1 && latest_finished.C>preceding_intraday.H
S := bias=-1 && latest_finished.C<preceding_intraday.L
required := two_complete_UTC_days
opposite_signal => reverse_full_position_or_flat_during_cooldown
IsBreakoutStopEnabled && C beyond opposite_entry_candle_edge => target=0
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CooldownBars | 10 |
| CandleType | 15 min |
| IsBreakoutStopEnabled | false |

## Исходный код

- [C#](CS/AnandsStrategy.cs)
- [Python](PY/anands_strategy.py)
