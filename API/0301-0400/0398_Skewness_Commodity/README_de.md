# Schiefe-Strategie für Rohstoff-Futures

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

Die K höchsten Scores werden gekauft, die K niedrigsten leerverkauft; je Position gilt Capital/(2K). Gruppen überlappen nicht, bei vollständigem Gleichstand ist das Ziel null. Ziele bleiben bis zur nächsten planmäßigen Entscheidung, ohne zusätzliche Stopps oder Gewinnziele.

Monatlich an der ersten geeigneten synchronen abgeschlossenen Kerze.

```text
r = daily_returns(WindowLength); score = mean((r - mean(r))^3) / SD_population(r)^3
zero_variance => score = 0; L = top(K, score); S = bottom(K, score)
```

Alle unterschiedlichen Eingaben benötigen abgeschlossene Kerzen mit gleicher Eröffnungszeit. C_d ist der letzte Schluss eines früheren UTC-Tages; der aktuelle Tag fehlt in historischen Scores. Gleichstände werden nach ID geordnet. Capital ist das feste Bruttobudget in gemeinsamer Kurswährung; MinTradeUsd erfordert USD-kompatible Preise. Zielmengen werden auf native Schritte abgerundet. Kleine Anpassungen entfallen, vollständige Schließungen umgehen das Minimum, Verkäufe kommen vor Käufen. Tatsächliche Ausführungen und alle offenen Orderteile werden berücksichtigt.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `WindowLength` | `20` |
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Daten und Ausführung

[C#](CS/SkewnessCommodityStrategy.cs) · [Python](PY/skewness_commodity_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
