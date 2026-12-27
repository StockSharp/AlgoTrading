# Стратегия пересечения МА с учётом состояния

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия выбирает различные пары скользящих средних в зависимости от наклона и положения цены относительно базовой EMA. Длинная позиция открывается при пересечении быстрой МА выше медленной и закрывается при обратном пересечении.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
rising := base_EMA[t]>base_EMA[t-SlopeLookback]
above := C>=base_EMA[t]
pair := (rising,above) selects {trend,retrace,counter,bear}_EMA_pair
L := cross_up(selected_fast,selected_slow)
S := false
X_L := cross_down(selected_fast,selected_slow)
previous_and_current_values := same_selected_pair
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

SlopeLookback отделяет наклон базовой EMA от текущего положения цены: наклон за один бар не позволяет получить все четыре режима.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 1 min |
| FastLength | 15 |
| SlowLength | 45 |
| CooldownBars | 350 |
| BaseLength | 100 |
| RetraceFastLength | 10 |
| RetraceSlowLength | 30 |
| CounterFastLength | 20 |
| CounterSlowLength | 60 |
| BearFastLength | 30 |
| BearSlowLength | 90 |
| SlopeLookback | 5 |

## Исходный код

- [C#](CS/StateAwareMaCrossStrategy.cs)
- [Python](PY/state_aware_ma_cross_strategy.py)
