# Стратегия Chandelier Exit с фильтром 200 EMA

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия определяет направление рынка по уровням Chandelier Exit, основанным на ATR. Сделки открываются только при пересечении уровня и подтверждении тренда 200-периодной EMA.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
ATR = Wilder_ATR(AtrPeriod)
long_raw = highest(close if IsCloseExtremums else high, AtrPeriod) - AtrMultiplier * ATR
short_raw = lowest(close if IsCloseExtremums else low, AtrPeriod) + AtrMultiplier * ATR
long_stop = max(long_raw, previous_long_stop) if previous_close > previous_long_stop else long_raw
short_stop = min(short_raw, previous_short_stop) if previous_close < previous_short_stop else short_raw
close > previous_short_stop -> direction = +1
else close < previous_long_stop -> direction = -1
direction_flip -> target = +Volume if direction > 0 && close > EMA(close, EmaLength)
    else -Volume if direction < 0 && close < EMA(close, EmaLength) else 0
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `AtrPeriod` | `22` |
| `AtrMultiplier` | `3` |
| `IsCloseExtremums` | `true` |
| `EmaLength` | `200` |
| `CandleType` | `00:01:00` |
