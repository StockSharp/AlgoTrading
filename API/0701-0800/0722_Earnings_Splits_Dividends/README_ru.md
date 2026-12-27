# Earnings Splits Dividends — Стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Подписка на рыночные новости отбирает полные слова заголовков earnings, splits и dividends, позволяет отключать каждую категорию, устраняет дубликаты и сохраняет подходящие заголовки. Торговые заявки не выставляются.

### Правила и формулы

Формулы явно определяют отсутствовавшие в исходном описании детали: подтверждение экстремумов, состав фильтров, объём и приоритет выхода.

```text
categories = earnings/earning | split/splits | dividend/dividends
tokenization = lowercase ASCII letters, whole words
accept = enabled category && (market-wide || same Security)
identity = news.Id ?? (ServerTime,Security,Headline)
EvaluateNews -> bool; AnnouncementCount; LastHeadline; information log; no orders
```

C# и Python публикуют одинаковые расчётные результаты. Завершённые наблюдения синхронизируются по времени публикации. Модуль формирует отчётные данные без торговых заявок.

### Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `IsEarningsEnabled` | `true` |
| `IsSplitsEnabled` | `true` |
| `IsDividendsEnabled` | `true` |

