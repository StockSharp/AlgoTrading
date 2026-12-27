# Стратегия CCI MACD

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Комбинирует пересечения CCI с фильтром MACD и полосами EMA/ATR для торговли по тренду.

## Правила расчёта и исполнения

Окна включают текущую завершённую свечу. Используется стандартное отклонение генеральной совокупности; указанные ATR и RSI сглаживаются по Уайлдеру. Пересечения сравнивают предыдущие и текущие значения обоих рядов.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
CCI = typical_price_CCI(CciLength)
MACD = EMA(close, MacdFast) - EMA(close, MacdSlow)
fast = EMA(close, EmaFastLength); slow = EMA(close, EmaSlowLength)
ATR = Wilder_ATR(AtrLength)
cross_up(CCI, 0) && MACD > 0 && close > fast && close > slow && close < fast + AtrMultiplier * ATR -> target = +Volume
cross_down(CCI, 0) && MACD < 0 && close < fast && close < slow && close > fast - AtrMultiplier * ATR -> target = -Volume
```

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CciLength` | `20` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `EmaFastLength` | `125` |
| `EmaSlowLength` | `750` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `2` |
| `CandleType` | `00:01:00` |
