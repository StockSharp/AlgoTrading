# Стратегия Commitment of Trader R

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Эта стратегия использует индикатор Williams %R и необязательный фильтр тренда на основе SMA. Длинная позиция открывается, когда %R превышает верхний порог и цена выше SMA. Короткая позиция открывается, когда %R падает ниже нижнего порога и цена ниже SMA. Позиции закрываются при выходе индикатора из зоны.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
high = highest_high(WilliamsPeriod); low = lowest_low(WilliamsPeriod)
R = -100 * (high - close) / (high - low)
flat_range -> no_signal
held_long && R < UpperThreshold -> target = 0
held_short && R > LowerThreshold -> target = 0
otherwise R > UpperThreshold && (!SmaEnabled || close > SMA(close, SmaLength)) -> target = +Volume
otherwise R < LowerThreshold && (!SmaEnabled || close < SMA(close, SmaLength)) -> target = -Volume
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `WilliamsPeriod` | `252` |
| `UpperThreshold` | `-10` |
| `LowerThreshold` | `-90` |
| `SmaEnabled` | `true` |
| `SmaLength` | `200` |
| `CandleType` | `1.00:00:00` |
