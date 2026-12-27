# Стратегия Z-Score Buy Sell

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия использует Z-score для определения экстремальных отклонений от скользящей средней.
Позиции открываются при превышении пороговых значений Z-score, а период ожидания предотвращает повторные сигналы.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
z := (C-SMA(C,RollingWindow))/population_std(C,RollingWindow)
L := z<-ZThreshold && elapsed_bars_since_long>=CoolDown
S := z>ZThreshold && elapsed_bars_since_short>=CoolDown
population_std=0 => no_signal
opposite_eligible_signal => reverse_full_position
cooldown_clocks := separate_long_and_short
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| CandleType | 1 min |
| RollingWindow | 80 |
| ZThreshold | 2.8 |
| CoolDown | 5 |

## Исходный код

- [C#](CS/ZScoreBuySellStrategy.cs)
- [Python](PY/z_score_buy_sell_strategy.py)
