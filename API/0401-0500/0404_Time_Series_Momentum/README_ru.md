# Моментум временного ряда

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Торговые правила

Ежемесячно, на первой синхронной допустимой завершённой свече.

```text
signal = sign(C_d / C_d[-MomentumPeriod] - 1)
sigma = SD_population(last VolPeriod daily returns) * sqrt(252)
scale = min(MaxLeverage, TargetVolatility / sigma); sigma == 0 => scale = 0
target_i = signal_i * floor((Capital / count(Universe)) * scale_i / current_price_i / VolumeStep_i) * VolumeStep_i
```

У всех различных входных инструментов нужна завершённая свеча с одинаковым временем открытия. C_d — последнее закрытие предыдущей даты UTC; текущая дата исключена из оценок по истории цен. Равные оценки упорядочиваются по ID. Capital — фиксированный валовой бюджет в общей валюте котирования; для MinTradeUsd нужны цены в единицах, совместимых с USD. Цели округляются вниз к шагу объёма. Малые корректировки пропускаются, полное закрытие допускается ниже MinTradeUsd, продажи предшествуют покупкам. Учитываются фактические исполнения и все ожидающие заявки.

`C_d[-n]` — закрытие на n наблюдавшихся дневных сессий раньше C_d. Рейтинг использует только предыдущие даты. `crosses above/below` сравнивает текущее и предыдущее сформированные значения; одно равенство не является пересечением.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| `MomentumPeriod` | `20` |
| `VolPeriod` | `14` |
| `CandleType` | `30 min` |
| `Universe` | `[]` |
| `TargetVolatility` | `0.1` |
| `MaxLeverage` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Данные и исполнение

[C#](CS/TimeSeriesMomentumStrategy.cs) · [Python](PY/time_series_momentum_strategy.py)

Это исполняемые торговые правила, а не утверждение о доходности. В календарных тестах целые свечи имеющегося BTC/TON-архива переносятся на заданные даты для проверки механики; это не история доходности акций, фондов, валют, сырья или отчётных событий.
