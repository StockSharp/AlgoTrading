# Стратегия DCA Simulation for CryptoCommunity
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Эта стратегия моделирует усреднение по времени с дополнительными защитными ордерами и трейлинг-тейк-профитом. Сначала открывается базовый ордер, затем возможны периодические покупки и усреднение при падении цены.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Бюджет предполагает инструмент с котировкой в валюте бюджета. Объём округляется вниз по шагу инструмента и проверяется по его ограничениям. Рыночное исполнение меняет фактическую сумму. Короткий архив или недостижимый порог прибыли не подтверждают выход с настройками по умолчанию.

```text
eligible dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
flat and eligible => buy BaseAmount in quote currency
average entry uses actual fills, not signal closes
held long: safetyPeak = max(safetyPeak,Close)
if IsSafetyEnabled and Close <= safetyPeak*(1-SafetyDeviationPercent/100):
    buy SafetyAmount; reset safetyPeak to this Close
else if IsDcaEnabled and elapsed finished bars since base entry % DcaEveryCandles == 0:
    buy DcaAmount
Close >= averageFilledEntry*(1+TakeProfitPercent/100) arms profit exit
armed and trailing disabled => full market close
armed and trailing enabled => track qualifying peak; Close <= peak*(1-TrailPercent/100) closes
profit exit has priority over additions; safety has priority over a simultaneous periodic buy
at/after EndDate, liquidate the actual long and stop buying
quantity = floored quote budget / signal Close within instrument bounds
exits use finished closes, not intrabar high/low; a market fill may differ
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Minutes` |
| `BaseAmount` | `100` |
| `DcaAmount` | `10` |
| `DcaEveryCandles` | `30` |
| `IsDcaEnabled` | `true` |
| `SafetyAmount` | `100` |
| `SafetyDeviationPercent` | `15` |
| `IsSafetyEnabled` | `true` |
| `TakeProfitPercent` | `1000` |
| `TrailPercent` | `25` |
| `IsTrailingEnabled` | `true` |
| `StartDate` | `2021-11-01T00:00:00Z` |
| `EndDate` | `9999-01-01T00:00:00Z` |
