# Библиотека Cleaner Screeners

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Скринер отдельно оценивает RSI каждого выбранного инструмента и публикует направление и силу сигнала. Поддерживаются от одного до семи инструментов; торговые заявки не создаются.

## Правила расчёта и исполнения

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
RSI[security] = Wilder_RSI(own_finished_closes, RsiLength)
GetSignal = Buy if RSI >= WeakThreshold
    else Sell if RSI <= 100 - WeakThreshold else null
IsStrong = RSI >= StrongThreshold || RSI <= 100 - StrongThreshold
orders = none
```

Результаты обновляются только новыми завершёнными свечами. Незавершённые, повторные и более старые входные данные сохраняют прежнее состояние. C# и Python выполняют одинаковые расчёты; модуль не регистрирует торговых заявок.

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `RsiLength` | `14` |
| `StrongThreshold` | `70` |
| `WeakThreshold` | `60` |
| `Securities` | `[]` |
| `CandleType` | `00:01:00` |
