# Double Vegas SuperTrend Enhanced — Стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Два SuperTrend изменяют множители по относительной волатильности своих Vegas-окон. Совпадение направлений даёт сигнал; TradeDirection ограничивает входы. Опциональный срок удержания и выбранные процентные стоп/прибыль работают от фактических исполнений.

### Правила и формулы

Формулы явно определяют отсутствовавшие в исходном описании детали: подтверждение экстремумов, состав фильтров, объём и приоритет выхода.

```text
adapt_i = Multiplier_i*(1+VolatilityAdjustment_i*SD(C,VegasWindow_i)/mean(C,VegasWindow_i))
ST_i = SuperTrend(ATR(AtrPeriod_i),adapt_i)
long/short = both ST directions agree && TradeDirection allows entry
TPSLCondition = Both | Stop | Profit | None
holdExit = UseHoldDays && CurrentTime-firstActualFillTime>=HoldDays*24h
firstActualFillTime resets when a filled order changes the position side
```

C# и Python используют приведённые правила на завершённых свечах. `C/O/H/L/V` — закрытие/открытие/максимум/минимум/объём; `A` — фактическая средняя цена исполнения входа. Для пересечений нужно предыдущее принятое наблюдение. Сигнальная заявка доводит фактическую позицию до полного целевого объёма. Защита проверяется по завершённому закрытию и отправляет рыночную заявку; исполнение ровно на уровне не гарантируется. Выход приоритетен. Даты и часы сессии заданы в UTC, сессия определяется по OpenTime свечи. Проценты задаются в процентных единицах (`1 = 1%`).

SMA, WMA и EMA используют завершённые наблюдения; начальное значение EMA — SMA. SD — стандартное отклонение с делителем N, регрессии используют номера наблюдений. Старший интервал собирается только из полного набора базовых свечей; последнее завершённое значение доступно до следующего полного интервала. Сигнал экстремума доступен после завершения всех правых подтверждающих свечей.

### Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `VegasWindow1` | `20` |
| `Multiplier1` | `3` |
| `VolatilityAdjustment1` | `1` |
| `AtrPeriod2` | `20` |
| `VegasWindow2` | `40` |
| `Multiplier2` | `4` |
| `VolatilityAdjustment2` | `1` |
| `TradeDirection` | `Both` |
| `UseHoldDays` | `false` |
| `HoldDays` | `5` |
| `TPSLCondition` | `Both` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
