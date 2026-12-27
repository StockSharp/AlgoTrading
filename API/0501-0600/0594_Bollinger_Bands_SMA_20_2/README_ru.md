# Стратегия Bollinger Bands SMA 20-2

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Эта стратегия использует полосы Боллинджера на основе простого скользящего среднего с периодом 20 и множителем стандартного отклонения 2. Покупка выполняется, когда цена пересекает нижнюю полосу снизу вверх, а продажа — когда цена пересекает верхнюю полосу сверху вниз. Позиции переворачиваются при появлении противоположного сигнала без явных стопов.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
mean = SMA(close, BollingerLength)
sd = population_STD(close, BollingerLength)
lower = mean - BollingerMultiplier * sd
upper = mean + BollingerMultiplier * sd
cross_up(close, lower) -> target = +Volume
cross_down(close, upper) -> target = -Volume
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
