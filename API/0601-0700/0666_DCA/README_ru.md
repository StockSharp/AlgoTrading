# Стратегия DCA
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия покупает фиксированную сумму котируемой валюты через равные промежутки времени: либо в выбранный день недели, либо через заданное число свечей. При достижении конечной даты при необходимости закрывает все позиции.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Бюджет предполагает инструмент с котировкой в валюте бюджета. Объём округляется вниз по шагу инструмента и проверяется по его ограничениям. Рыночное исполнение меняет фактическую сумму. Короткий архив или недостижимый порог прибыли не подтверждают выход с настройками по умолчанию.

```text
dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
UseDayOfWeek=false: buy after every EveryXCandles eligible online finished candles
UseDayOfWeek=true: buy at most once on each selected UTC weekday date
quantity = floor(min(CapitalToInvest/Close,MaxVolume)/VolumeStep)*VolumeStep
skip quantities below MinVolume; decimal arithmetic preserves exact step multiples
each order adds to the actual held long; no shorts or EMA signal
at/after EndDate stop buying
CloseAllOnLastCandle=true liquidates the actual remaining long once at/after EndDate
false leaves the accumulated holding; no forced test-end liquidation
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `5 Minutes` |
| `CapitalToInvest` | `200` |
| `StartDate` | `DateTime.MinValue` |
| `EndDate` | `DateTime.MaxValue` |
| `CloseAllOnLastCandle` | `false` |
| `UseDayOfWeek` | `false` |
| `DayOfWeek` | `DayOfWeek.Wednesday` |
| `EveryXCandles` | `72` |
