# Earnings Splits Dividends — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Abonniert Nachrichten und filtert ganze Wörter zu Ergebnissen, Splits und Dividenden mit getrennten Schaltern, Duplikatfilter und Protokoll. Keine Orders.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
categories = earnings/earning | split/splits | dividend/dividends
tokenization = lowercase ASCII letters, whole words
accept = enabled category && (market-wide || same Security)
identity = news.Id ?? (ServerTime,Security,Headline)
EvaluateNews -> bool; AnnouncementCount; LastHeadline; information log; no orders
```

C# und Python veröffentlichen dieselben Ergebnisse. Abgeschlossene Beobachtungen werden nach Veröffentlichungszeit synchronisiert. Das Modul meldet Daten ohne Handelsorders.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `IsEarningsEnabled` | `true` |
| `IsSplitsEnabled` | `true` |
| `IsDividendsEnabled` | `true` |

