# Währungs-PPP-Wert-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

Die K höchsten Scores werden gekauft, die K niedrigsten leerverkauft; je Position gilt Capital/(2K). Gruppen überlappen nicht, bei vollständigem Gleichstand ist das Ziel null. Ziele bleiben bis zur nächsten planmäßigen Entscheidung, ohne zusätzliche Stopps oder Gewinnziele.

Monatlich an der ersten geeigneten synchronen abgeschlossenen Kerze.

```text
score = PppValue / current_price - 1; L = top(K, score); S = bottom(K, score)
```

Alle unterschiedlichen Eingaben benötigen abgeschlossene Kerzen mit gleicher Eröffnungszeit. C_d ist der letzte Schluss eines früheren UTC-Tages; der aktuelle Tag fehlt in historischen Scores. Gleichstände werden nach ID geordnet. Capital ist das feste Bruttobudget in gemeinsamer Kurswährung; MinTradeUsd erfordert USD-kompatible Preise. Zielmengen werden auf native Schritte abgerundet. Kleine Anpassungen entfallen, vollständige Schließungen umgehen das Minimum, Verkäufe kommen vor Käufen. Tatsächliche Ausführungen und alle offenen Orderteile werden berücksichtigt.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `CandleType` | `4 h` |
| `Universe` | `[]` |
| `K` | `1` |
| `PppHistoryFile` | `null` — Erforderlicher Pfad |
| `MaxAge` | `365 d` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Daten und Ausführung

`PppHistoryFile`

Die CSV nutzt die folgende Kopfzeile, UTC-Zeitstempel im .NET-O-Format, positive Faktoren und eindeutige Publikation/Instrument-Paare. SharesShort darf null sein. Maßgeblich ist die letzte Veröffentlichung bis zum tatsächlichen synchronen Kerzenschluss und höchstens MaxAge alt. Fehlende Werte verschieben neue Allokationen und setzen alte Ziele bei der Umschichtung auf null. Faktoren werden nicht aus OHLC erfunden.

```csv
PublishedAt,SecurityId,PppValue
```

[C#](CS/CurrencyPPPValueStrategy.cs) · [Python](PY/currency_ppp_value_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
