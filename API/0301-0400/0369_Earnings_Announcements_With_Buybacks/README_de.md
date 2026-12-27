# Gewinnankündigungen mit Aktienrückkäufen

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
L: EventDate - DaysBefore <= date <= EventDate AND BuybackActive == 1
X_L: date >= EventDate + DaysAfter
```

EarningsCalendarFile ist erforderlich: PublishedAt als UTC .NET O, EventDate als yyyy-MM-dd, BuybackActive als 0 oder 1. Nur die letzte bis zum tatsächlichen Kerzenschluss veröffentlichte Aktualisierung gilt. Abstände zählen Montag–Freitag. Je bekanntem Ereignis ein Einstieg mit Volume; planmäßiger Ausstieg schließt vollständig, offene Orders verhindern Duplikate. Keine synthetischen Berichtstermine oder kursbasierten Rückkäufe.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

## Standardparameter

| Parameter | Standard |
|---|---|
| `DaysBefore` | `5` |
| `DaysAfter` | `1` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — Erforderlicher Pfad |

## Daten und Ausführung

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementsWithBuybacksStrategy.cs) · [Python](PY/earnings_announcements_with_buybacks_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
