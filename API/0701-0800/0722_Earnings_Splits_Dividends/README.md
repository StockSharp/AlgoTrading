# Earnings Splits Dividends — Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

A market news subscription filters complete headline words for earnings, splits and dividends, supports independent category switches, deduplicates announcements and records matching headlines. It never submits trading orders.

### Rules and formulas

The formulas define choices that the original description left unspecified, including pivot confirmation, filter composition, sizing and exit priority.

```text
categories = earnings/earning | split/splits | dividend/dividends
tokenization = lowercase ASCII letters, whole words
accept = enabled category && (market-wide || same Security)
identity = news.Id ?? (ServerTime,Security,Headline)
EvaluateNews -> bool; AnnouncementCount; LastHeadline; information log; no orders
```

C# and Python expose the same calculated outputs. Finished observations are synchronized by their published time. This module reports data and submits no trading orders.

### Parameters and defaults

| Parameter | Default |
|---|---|
| `IsEarningsEnabled` | `true` |
| `IsSplitsEnabled` | `true` |
| `IsDividendsEnabled` | `true` |

