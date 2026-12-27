# Стратегия Daily Play Ace Spectrum
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия, повторяющая индикатор TradingView "Day Play Ace Spectrum". Она рисует линии между прошлыми ценами открытия и предназначена исключительно для визуализации без торговых сигналов.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Результаты обновляются только новыми завершёнными свечами. Незавершённые, повторные и более старые входные данные сохраняют прежнее состояние. C# и Python выполняют одинаковые расчёты; модуль не регистрирует торговых заявок.

```text
retain the latest LookbackPeriod finished candle open times and opening prices
each new finished candle connects every retained previous open to its current open
left endpoint = (previous OpenTime, previous OpenPrice)
right endpoint = (current OpenTime, current OpenPrice)
LineCount, GetStartTime/Price and EndTime/Price expose the current bounded geometry
an attached StockSharp chart receives the line endpoints; no chart is required for calculation
active, duplicate and older candles leave geometry unchanged; no orders
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Days` |
| `LookbackPeriod` | `20` |

