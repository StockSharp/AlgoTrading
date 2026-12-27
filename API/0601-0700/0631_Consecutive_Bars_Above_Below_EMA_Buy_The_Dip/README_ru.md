# Стратегия Consecutive Bars Above Below EMA Buy The Dip

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия покупает после нескольких подряд закрытий ниже скользящей средней и выходит, когда цена закрытия превышает максимум предыдущей свечи.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
average = EMA(close, AverageLength) if IsEma else SMA(close, AverageLength)
below_count = below_count + 1 if close < average else 0
flat && below_count >= ConsecutiveBars -> target = +Volume
long && close > previous_high -> target = 0
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `AverageLength` | `20` |
| `ConsecutiveBars` | `3` |
| `IsEma` | `true` |
| `CandleType` | `00:01:00` |
