# Автоматические уровни Fibonacci и веер Gann

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Аналитическая стратегия не выставляет заявки. Она публикует и пишет в журнал FibonacciLevels и GannLevels.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
orders := 0
swing_high/low := newest_observed_rolling_extreme(ChannelLength)
FibonacciLevels := last_swing-swing_range*{0,0.236,0.382,0.5,0.618,0.786,1}
slope := swing_range/observed_bars_between_swings
GannLevels := last_swing+slope*{1/8,1/4,1/3,1/2,1,2,3,4,8}*(elapsed_bars+1)
outputs := public_readonly_levels + log
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 1 min |
| ChannelLength | 20 |

## Исходный код

- [C#](CS/AutoFiboGannFanRetracementsStrategy.cs)
- [Python](PY/auto_fibo_gann_fan_retracements_strategy.py)
