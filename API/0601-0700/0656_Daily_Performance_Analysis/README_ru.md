# Стратегия Daily Performance Analysis
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Отслеживает результативность по дням недели и дням месяца, торгуя смену направления SuperTrend.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

```text
A = WilderATR(AtrLength); basicU/L = (High+Low)/2 +/- AtrMultiplier*A
U = basicU if basicU < previousU or previousClose > previousU, else previousU
L = basicL if basicL > previousL or previousClose < previousL, else previousL
initial formed direction = bullish; initial formation alone does not trade
bearish -> bullish when Close > U: target +Volume
bullish -> bearish when Close < L: target -Volume
TradingView direction -1 means bullish, +1 bearish (downward sign change buys)
realizedGross = closedQuantity*(actualExitFill-weightedActualEntryFill)*positionSign
group gross price profit by UTC closing-fill weekday and day of month
fees, financing and contract multiplier are excluded; reset clears report totals
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Minutes` |
| `AtrLength` | `10` |
| `AtrMultiplier` | `3` |
