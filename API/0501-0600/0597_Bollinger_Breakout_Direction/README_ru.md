# Пробой Боллинджера с направлением

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует пробои полос Боллинджера с фильтром RSI. Можно выбирать только лонг, только шорт или оба направления. Стоп‑лосс и тейк‑профит фиксированы по заданному соотношению риск/прибыль.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
allowed(side) = TradeDirection == null || TradeDirection == side
bands = SMA(close, BollingerLength) +/- BollingerMultiplier * population_STD(close, BollingerLength)
rsi = Wilder_RSI(close, RsiLength)
flat && close > upper && rsi > RsiMidline && allowed(Buy) -> target = +Volume
flat && close < lower && rsi < RsiMidline && allowed(Sell) -> target = -Volume
distance = actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
long_exit = next_low <= stop || next_high >= profit
short_exit = next_high >= stop || next_low <= profit
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Защитные уровни отсчитываются от фактических входных исполнений. High/low проверяются на следующих завершённых свечах; после свечи отправляется рыночная заявка на полное закрытие. При касании обоих уровней приоритет у стопа.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `RsiMidline` | `50` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `TradeDirection` | `null` |
| `CandleType` | `00:01:00` |
