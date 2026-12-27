# Структура сроков в сырьевых рынках

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Торговые правила

Ребалансировка выполняется ежемесячно на синхронных завершённых свечах. При смене знака carry удерживаемой позиции или наступлении окна RollDays допустимые кривые пересматриваются сразу; освободившееся распределение может получить следующая подходящая кривая.

```text
Curves = ["frontId|deferredId", ...]; expiry_deferred > expiry_front
carry = log(price_front / price_deferred) * 365 / (expiry_deferred - expiry_front).TotalDays
L: K highest positive carry; S: K lowest negative carry; traded instruments = front contracts
budget_per_leg = Capital / (2 * K)
X: candle_date >= expiry_front.Date - RollDays; rollover requires another configured eligible curve
```

У всех различных входных инструментов нужна завершённая свеча с одинаковым временем открытия. C_d — последнее закрытие предыдущей даты UTC; текущая дата исключена из оценок по истории цен. Равные оценки упорядочиваются по ID. Capital — фиксированный валовой бюджет в общей валюте котирования; для MinTradeUsd нужны цены в единицах, совместимых с USD. Цели округляются вниз к шагу объёма. Малые корректировки пропускаются, полное закрытие допускается ниже MinTradeUsd, продажи предшествуют покупкам. Учитываются фактические исполнения и все ожидающие заявки.

`C_d[-n]` — закрытие на n наблюдавшихся дневных сессий раньше C_d. Рейтинг использует только предыдущие даты. `crosses above/below` сравнивает текущее и предыдущее сформированные значения; одно равенство не является пересечением.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `30 min` |
| `Curves` | `[]` |
| `K` | `1` |
| `RollDays` | `5` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Данные и исполнение

[C#](CS/TermStructureCommoditiesStrategy.cs) · [Python](PY/term_structure_commodities_strategy.py)

Это исполняемые торговые правила, а не утверждение о доходности. В календарных тестах целые свечи имеющегося BTC/TON-архива переносятся на заданные даты для проверки механики; это не история доходности акций, фондов, валют, сырья или отчётных событий.
