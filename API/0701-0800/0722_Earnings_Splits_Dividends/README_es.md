# Earnings Splits Dividends — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Suscribe noticias y filtra palabras completas de resultados, splits y dividendos, con categorías independientes, deduplicación y registro. Sin órdenes.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
categories = earnings/earning | split/splits | dividend/dividends
tokenization = lowercase ASCII letters, whole words
accept = enabled category && (market-wide || same Security)
identity = news.Id ?? (ServerTime,Security,Headline)
EvaluateNews -> bool; AnnouncementCount; LastHeadline; information log; no orders
```

C# y Python publican los mismos resultados. Las observaciones terminadas se sincronizan por fecha de publicación. El módulo informa datos sin enviar órdenes.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `IsEarningsEnabled` | `true` |
| `IsSplitsEnabled` | `true` |
| `IsDividendsEnabled` | `true` |

