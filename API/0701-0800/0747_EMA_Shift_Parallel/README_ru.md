# EMA Shift Parallel — Стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Пересечения сдвинутой вниз/вверх быстрой EMA независимо задают лонг/шорт. Отдельные фиксированные стопы и активируемый трейлинг сторон используют фактические исполнения. Переключатели направлений и отключаемые обратные сигналы закрытия независимы; выход приоритетен.

### Правила и формулы

Формулы явно определяют отсутствовавшие в исходном описании детали: подтверждение экстремумов, состав фильтров, объём и приоритет выхода.

```text
longLine = fastEMA*(1-LongShiftPercent/100)
shortLine = fastEMA*(1+ShortShiftPercent/100)
long = IsLongEnabled && crossUp(longLine,slowEMA)
short = IsShortEnabled && crossDown(shortLine,slowEMA)
stop = A*sideStopPercent/100
trailActive = favorable(bestClose-A)>=A*sideTrailingActivationPercent/100
trailDistance = A*sideTrailingOffsetPercent/100
exit = stop || activated trail || (IsCloseSignalEnabled && adverse side-line cross)
```

C# и Python используют приведённые правила на завершённых свечах. `C/O/H/L/V` — закрытие/открытие/максимум/минимум/объём; `A` — фактическая средняя цена исполнения входа. Для пересечений нужно предыдущее принятое наблюдение. Сигнальная заявка доводит фактическую позицию до полного целевого объёма. Защита проверяется по завершённому закрытию и отправляет рыночную заявку; исполнение ровно на уровне не гарантируется. Выход приоритетен. Даты и часы сессии заданы в UTC, сессия определяется по OpenTime свечи. Проценты задаются в процентных единицах (`1 = 1%`).

SMA, WMA и EMA используют завершённые наблюдения; начальное значение EMA — SMA. SD — стандартное отклонение с делителем N, регрессии используют номера наблюдений. Старший интервал собирается только из полного набора базовых свечей; последнее завершённое значение доступно до следующего полного интервала. Сигнал экстремума доступен после завершения всех правых подтверждающих свечей.

### Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 min` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |
| `FastEmaLength` | `10` |
| `SlowEmaLength` | `30` |
| `LongShiftPercent` | `0.1` |
| `ShortShiftPercent` | `0.1` |
| `LongStopPercent` | `2` |
| `ShortStopPercent` | `2` |
| `LongTrailingActivationPercent` | `1` |
| `ShortTrailingActivationPercent` | `1` |
| `LongTrailingOffsetPercent` | `0.5` |
| `ShortTrailingOffsetPercent` | `0.5` |
| `IsCloseSignalEnabled` | `true` |
