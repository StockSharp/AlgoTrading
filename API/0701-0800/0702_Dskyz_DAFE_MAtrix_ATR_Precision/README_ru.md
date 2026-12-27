# Dskyz DAFE MAtrix ATR Precision — Стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Выбираемые пары EMA/SMA/WMA торгуют по своему соотношению с фильтрами объёма, ATR, сессии UTC и отключаемого тренда EMA. Фиксированный ATR-стоп, ATR-цель и ATR-трейлинг имеют приоритет выхода. TradeQuantity — полный целевой объём.

### Правила и формулы

Формулы явно определяют отсутствовавшие в исходном описании детали: подтверждение экстремумов, состав фильтров, объём и приоритет выхода.

```text
MA(type) = EMA | SMA | WMA
long/short = sign(fastMA-slowMA), with optional EMA trend filter
entryFilters = V>=MinimumVolume && ATR*AtrMultiplier>=VolatilityThreshold && UTC session
stop/target/trail distances = ATR*[FixedStopAtrMultiplier,ProfitTargetAtrMultiplier,TrailingStopAtrMultiplier]
targetQuantity = +/-TradeQuantity
```

C# и Python используют приведённые правила на завершённых свечах. `C/O/H/L/V` — закрытие/открытие/максимум/минимум/объём; `A` — фактическая средняя цена исполнения входа. Для пересечений нужно предыдущее принятое наблюдение. Сигнальная заявка доводит фактическую позицию до полного целевого объёма. Защита проверяется по завершённому закрытию и отправляет рыночную заявку; исполнение ровно на уровне не гарантируется. Выход приоритетен. Даты и часы сессии заданы в UTC, сессия определяется по OpenTime свечи. Проценты задаются в процентных единицах (`1 = 1%`).

SMA, WMA и EMA используют завершённые наблюдения; начальное значение EMA — SMA. SD — стандартное отклонение с делителем N, регрессии используют номера наблюдений. Старший интервал собирается только из полного набора базовых свечей; последнее завершённое значение доступно до следующего полного интервала. Сигнал экстремума доступен после завершения всех правых подтверждающих свечей.

### Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 min` |
| `FastMaType` | `EMA` |
| `FastMaLength` | `9` |
| `SlowMaType` | `SMA` |
| `SlowMaLength` | `30` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `1` |
| `UseTrendFilter` | `true` |
| `TrendMaLength` | `100` |
| `MinimumVolume` | `0` |
| `VolatilityThreshold` | `0` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `TrailingStopAtrMultiplier` | `2` |
| `ProfitTargetAtrMultiplier` | `3` |
| `FixedStopAtrMultiplier` | `2` |
| `TradeQuantity` | `1` |
