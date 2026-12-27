# Стратегия BTC Trading Robot

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия пробоя, основанная на канале Дончиана. Открывает длинную позицию при выходе цены выше верхней границы и короткую при падении ниже нижней. Тейк-профит и трейлинг-стоп рассчитываются как проценты от текущей цены.

## Торговые правила

Формулы ниже задают правила входа, выхода и управления позицией. Имена параметров соответствуют публичным настройкам обеих реализаций.

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L / S обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
channel := prior BarsN candles, excluding current
session := UTC StartHour-EndHour, including overnight ranges
L := session && C>channel.high
S := session && C<channel.low
stop := E +/- StopLossPercent%
take := E +/- TakeProfitPercent%
trail := favorable_peak +/- TrailingPercent%
protection_scope := all_hours
```

## Данные и исполнение

Сигналы используют завершённые свечи и сформированную историю. Объём заявки рассчитывается от фактически исполненной позиции; полный разворот включает закрытие существующей позиции. Учитываются ограничения объёма инструмента и его шаг.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| StopLossPercent | 3 |
| TakeProfitPercent | 5 |
| CandleType | 1 min |
| BarsN | 20 |
| TrailingPercent | 2 |
| StartHour | 0 |
| EndHour | 24 |

## Исходный код

- [C#](CS/BtcTradingRobotStrategy.cs)
- [Python](PY/btc_trading_robot_strategy.py)
