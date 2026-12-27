# Стратегия Covid Statistics Tracker
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует на основании коэффициента роста подтверждённых случаев COVID-19.
Продаёт при ускорении роста и покупает при замедлении.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Внешние наблюдения нужно передать явно. Проверки механики на BTC/TON не подтверждают экономический смысл или доходность этих рядов. Пропуски и будущие публикации нельзя заменять ценой торгуемого инструмента.

```text
PublishCases(region, publishedUtc, cumulativeCases) supplies external observations
publications for each region must increase in time, with nondecreasing nonnegative cases
only Region observations with publishedUtc <= candle.OpenTime are visible
L = Lookback; require 2*L+1 visible observations
growth = (cases[-1]-cases[-1-L]) / (cases[-1-L]-cases[-1-2*L])
zero denominator or insufficient publications => no signal
growth < 1 => target +Volume; growth > 1 => target -Volume; growth == 1 => hold
market OHLC is execution data only; no automatic COVID download or price proxy
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `5 Minutes` |
| `Region` | `"US"` |
| `Lookback` | `2` |
