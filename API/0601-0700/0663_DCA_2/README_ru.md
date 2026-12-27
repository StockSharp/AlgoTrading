# Стратегия DCA 2
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия покупает, когда зелёная свеча Heikin Ashi следует за красной в заданном диапазоне лет. Позиция частично закрывается при пересечении RSI ниже порога или достижении конечной даты.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

```text
HAclose = (Open+High+Low+Close)/4
first HAopen = (Open+Close)/2; next HAopen = (previousHAopen+previousHAclose)/2
after WilderRSI(Close,RsiLength) forms, red HA -> green HA adds Volume
StartYear <= current UTC decision year <= EndYear gates entries
held long and previousRSI >= ExitRsi and RSI < ExitRsi => reduce by ExitPercent
reduction = floor(actualPosition*ExitPercent/100/VolumeStep)*VolumeStep
at first decision year > EndYear reduce once by ExitPercent, then stop all activity
ExitPercent < 100 can intentionally leave a residual long after the end year
skip reductions below minimum volume; never short
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Minutes` |
| `StartYear` | `2021` |
| `EndYear` | `9999` |
| `ExitPercent` | `50` |
| `ExitRsi` | `70` |
| `RsiLength` | `14` |
