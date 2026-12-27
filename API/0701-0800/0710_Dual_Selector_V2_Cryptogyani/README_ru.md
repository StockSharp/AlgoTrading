# Dual Selector V2 Cryptogyani — Стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Режим 1 покупает пересечение быстрой SMA над медленной и выходит по фиксированной прибыли либо активируемому трейлингу прибыли. Режим 2 дополнительно требует SMA завершённого старшего интервала, один раз частично фиксирует прибыль и удерживает остаток до ATR-стопа.

### Правила и формулы

Формулы явно определяют отсутствовавшие в исходном описании детали: подтверждение экстремумов, состав фильтров, объём и приоритет выхода.

```text
entry = crossUp(SMA(C,FastLength),SMA(C,SlowLength))
selector1Exit = fixed A*(1+TakeProfitPercent/100)
    OR activated bestClose*(1-TrailingProfitPercent/100)
selector2Entry = entry && C>completedHTFSMA
selector2Exit = one partial profit at A*(1+TakeProfitPercent/100), then ATR stop
partialRemaining = floor(position*(1-PartialProfitPercent/100)/VolumeStep)*VolumeStep
```

C# и Python используют приведённые правила на завершённых свечах. `C/O/H/L/V` — закрытие/открытие/максимум/минимум/объём; `A` — фактическая средняя цена исполнения входа. Для пересечений нужно предыдущее принятое наблюдение. Сигнальная заявка доводит фактическую позицию до полного целевого объёма. Защита проверяется по завершённому закрытию и отправляет рыночную заявку; исполнение ровно на уровне не гарантируется. Выход приоритетен. Даты и часы сессии заданы в UTC, сессия определяется по OpenTime свечи. Проценты задаются в процентных единицах (`1 = 1%`).

SMA, WMA и EMA используют завершённые наблюдения; начальное значение EMA — SMA. SD — стандартное отклонение с делителем N, регрессии используют номера наблюдений. Старший интервал собирается только из полного набора базовых свечей; последнее завершённое значение доступно до следующего полного интервала. Сигнал экстремума доступен после завершения всех правых подтверждающих свечей.

### Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 min` |
| `StrategySelector` | `1` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `IsTrailingProfitEnabled` | `false` |
| `TakeProfitPercent` | `2` |
| `TrailingProfitPercent` | `1` |
| `PartialProfitPercent` | `50` |
| `AtrPeriod` | `14` |
| `StopAtrMultiplier` | `2` |
