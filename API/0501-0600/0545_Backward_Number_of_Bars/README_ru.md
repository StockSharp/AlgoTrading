# Стратегия "Назад на N баров"

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

AnchorTime задаётся в UTC; DateTime.MinValue фиксирует время запуска стратегии.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
anchor := AnchorTime=DateTime.MinValue ? startup_UTC : AnchorTime
inside := OpenTime in [anchor-BarCount*CandleType,anchor]
target := inside ? Volume : 0
!inside => target=0
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 1 min |
| BarCount | 50 |
| AnchorTime | DateTime.MinValue |

## Исходный код

- [C#](CS/BackwardNumberOfBarsStrategy.cs)
- [Python](PY/backward_number_of_bars_strategy.py)
