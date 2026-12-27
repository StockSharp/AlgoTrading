# Парный трейдинг страновых ETF

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Торговые правила

```text
ratio = price_1 / price_2; z = (ratio - SMA(ratio, WindowLength)) / SD_population(ratio, WindowLength)
z <= -EntryThreshold => L1 + S2; z >= EntryThreshold => S1 + L2
X_pair: long_ratio AND z >= -ExitThreshold; short_ratio AND z <= ExitThreshold
X_pair: sum(position_i * (price_i - actual_average_entry_i)) <= -sum(abs(position_i) * actual_average_entry_i) * StopLoss / 100
budget_per_leg = Capital / 2; each pair exit closes both actual holdings
```

У всех различных входных инструментов нужна завершённая свеча с одинаковым временем открытия. C_d — последнее закрытие предыдущей даты UTC; текущая дата исключена из оценок по истории цен. Равные оценки упорядочиваются по ID. Capital — фиксированный валовой бюджет в общей валюте котирования; для MinTradeUsd нужны цены в единицах, совместимых с USD. Цели округляются вниз к шагу объёма. Малые корректировки пропускаются, полное закрытие допускается ниже MinTradeUsd, продажи предшествуют покупкам. Учитываются фактические исполнения и все ожидающие заявки.

После сигнальной заявки CooldownBars блокирует новые входы на указанное число последующих сформированных отсчётов. Сигнальные выходы и штатная защита продолжают работать во время паузы.

`C_d[-n]` — закрытие на n наблюдавшихся дневных сессий раньше C_d. Рейтинг использует только предыдущие даты. `crosses above/below` сравнивает текущее и предыдущее сформированные значения; одно равенство не является пересечением.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| `Security2Id` | `TONUSDT@BNBFT` |
| `WindowLength` | `24` |
| `EntryThreshold` | `1.4` |
| `ExitThreshold` | `0.35` |
| `CooldownBars` | `8` |
| `StopLoss` | `3` |
| `CandleType` | `4 h` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Данные и исполнение

[C#](CS/PairsTradingCountryETFsStrategy.cs) · [Python](PY/pairs_trading_country_etfs_strategy.py)

Это исполняемые торговые правила, а не утверждение о доходности. В календарных тестах целые свечи имеющегося BTC/TON-архива переносятся на заданные даты для проверки механики; это не история доходности акций, фондов, валют, сырья или отчётных событий.
