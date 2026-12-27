# Стратегия DCA с возвращением к среднему и полосами Боллинджера
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Покупает фиксированную сумму долларов при пересечении цены ниже нижней полосы Боллинджера или в первый день каждого месяца. Все позиции закрываются в заданную дату.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Бюджет предполагает инструмент с котировкой в валюте бюджета. Объём округляется вниз по шагу инструмента и проверяется по его ограничениям. Рыночное исполнение меняет фактическую сумму. Короткий архив или недостижимый порог прибыли не подтверждают выход с настройками по умолчанию.

```text
M = SMA(Close,BollingerPeriod); L = M-BollingerMultiplier*populationSD(Close)
dates: OpenDate.Date <= candle.OpenTime.Date < CloseDate.Date
Bollinger signal: previousClose >= previousL and Close < L
monthly signal: first eligible formed finished candle in each new UTC calendar month
StrategyMode=Bollinger/Monthly/Combined selects the signals; simultaneous signals make one order
each signal buys floor(min(InvestmentAmount/Close,MaxVolume)/VolumeStep)*VolumeStep
quantities below MinVolume are skipped; all purchases add to the actual long
at/after CloseDate, sell the full remaining long once
decimal arithmetic preserves exact volume-step multiples in both languages
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `5 Minutes` |
| `InvestmentAmount` | `200` |
| `OpenDate` | `DateTime.MinValue` |
| `CloseDate` | `DateTime.MaxValue` |
| `StrategyMode` | `"Combined"` |
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
