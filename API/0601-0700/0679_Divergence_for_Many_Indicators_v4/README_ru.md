# Divergence for Many Indicators v4 — Стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

На подтверждённых экстремумах подсчитываются обычные дивергенции RSI, гистограммы MACD, Stochastic, CCI, Momentum, OBV и MFI. Два согласованных голоса открывают или разворачивают позицию; процентная защита имеет приоритет.

### Правила и формулы

Формулы явно определяют отсутствовавшие в исходном описании детали: подтверждение экстремумов, состав фильтров, объём и приоритет выхода.

```text
oscillators = [RSI, MACDHistogram, Stochastic, CCI, C-C[MomentumPeriod], OBV, MFI]
OBV += sign(C-prior(C))*V
MFI = 100*sum(positiveTypicalMoney)/(sum(positiveTypicalMoney)+sum(negativeTypicalMoney))
entry = count(agreeing regular divergence votes)>=MinDivergence
exit = adverse StopLossPercent || favorable TakeProfitPercent || opposite divergence
```

C# и Python используют приведённые правила на завершённых свечах. `C/O/H/L/V` — закрытие/открытие/максимум/минимум/объём; `A` — фактическая средняя цена исполнения входа. Для пересечений нужно предыдущее принятое наблюдение. Сигнальная заявка доводит фактическую позицию до полного целевого объёма. Защита проверяется по завершённому закрытию и отправляет рыночную заявку; исполнение ровно на уровне не гарантируется. Выход приоритетен. Даты и часы сессии заданы в UTC, сессия определяется по OpenTime свечи. Проценты задаются в процентных единицах (`1 = 1%`).

SMA, WMA и EMA используют завершённые наблюдения; начальное значение EMA — SMA. SD — стандартное отклонение с делителем N, регрессии используют номера наблюдений. Старший интервал собирается только из полного набора базовых свечей; последнее завершённое значение доступно до следующего полного интервала. Сигнал экстремума доступен после завершения всех правых подтверждающих свечей.

### Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `5 min` |
| `PivotLeft` | `5` |
| `PivotRight` | `5` |
| `MinDivergence` | `2` |
| `RsiPeriod` | `14` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `StochasticPeriod` | `14` |
| `CciPeriod` | `20` |
| `MomentumPeriod` | `10` |
| `MfiPeriod` | `14` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
