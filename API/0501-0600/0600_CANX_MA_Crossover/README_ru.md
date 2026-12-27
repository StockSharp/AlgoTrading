# Стратегия CANX MA Crossover

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует пересечения EMA медианной цены (HL2). Лонг открывается при пересечении быстрой EMA выше медленной. Если режим только лонг отключен, при пересечении вниз открывается шорт. Фильтр по году старта не позволяет торговать раньше указанной даты.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HL2 = (high + low) / 2
fast = EMA(HL2, FastEmaPeriod)
slow = EMA(HL2, FastEmaPeriod * Multiplier)
UTC_year < StartYear -> no_new_signal
cross_up(fast, slow) -> target = +Volume
cross_down(fast, slow) -> target = 0 if IsLongOnly else -Volume
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `FastEmaPeriod` | `12` |
| `Multiplier` | `3` |
| `IsLongOnly` | `true` |
| `StartYear` | `2000` |
| `CandleType` | `00:01:00` |
