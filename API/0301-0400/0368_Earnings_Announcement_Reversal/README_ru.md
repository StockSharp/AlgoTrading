# Стратегия Earnings Announcement Reversal

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Торговые правила

```text
R = 100 * (prior_daily_close / prior_daily_close[-LookbackDays] - 1)
date == EventDate: R >= ReversalThreshold => S; R <= -ReversalThreshold => L; R == 0 => no_entry
X_L, X_S: date >= EventDate + HoldingDays
```

EarningsCalendarFile обязателен. PublishedAt — UTC .NET O, EventDate — yyyy-MM-dd, BuybackActive — 0 или 1. Для события допустимо последнее обновление, опубликованное к фактическому закрытию свечи. Смещения считаются по дням понедельник–пятница. Объём входа Volume применяется один раз на известное событие; выход по расписанию закрывает всю фактическую позицию, незавершённые заявки блокируют повтор. Синтетического цикла отчётов и имитации buyback по цене нет.

`C_d[-n]` — закрытие на n наблюдавшихся дневных сессий раньше C_d. Рейтинг использует только предыдущие даты. `crosses above/below` сравнивает текущее и предыдущее сформированные значения; одно равенство не является пересечением.

Отдельного стоп-лосса и тейк-профита нет; перечисленные сигналы выхода полностью закрывают позицию по рынку.

## Параметры по умолчанию

| Параметр | По умолчанию |
|---|---|
| `LookbackDays` | `5` |
| `HoldingDays` | `3` |
| `ReversalThreshold` | `1.2` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — Обязательный путь |

## Данные и исполнение

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementReversalStrategy.cs) · [Python](PY/earnings_announcement_reversal_strategy.py)

Это исполняемые торговые правила, а не утверждение о доходности. В календарных тестах целые свечи имеющегося BTC/TON-архива переносятся на заданные даты для проверки механики; это не история доходности акций, фондов, валют, сырья или отчётных событий.
