# Стратегия Berlin Candles

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия использует собственные свечи Berlin, построенные на сглаженных значениях Heikin Ashi. Длинная позиция открывается, когда бычья свеча Berlin закрывается выше линии Дончиана. Короткая позиция открывается, когда медвежья свеча закрывается ниже этой линии.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
HA_C := (O+H+L+C)/4
HA_O := (previous_HA_O+previous_HA_C)/2
body := EMA(HA_C,Smoothing)-EMA(HA_O,Smoothing)
baseline := (highest(H,BaselinePeriod)+lowest(L,BaselinePeriod))/2
L := body>0 && smoothed_HA_C>baseline
S := body<0 && smoothed_HA_C<baseline
opposite_signal => reverse_full_position
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| Smoothing | 1 |
| BaselinePeriod | 26 |
| CandleType | 5 min |

## Исходный код

- [C#](CS/BerlinCandlesStrategy.cs)
- [Python](PY/berlin_candles_strategy.py)
