# Rotationsstrategie nach Asset-Klassen-Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

Capital wird gleichmäßig auf die gewählten Spitzenwerte verteilt, alle anderen Ziele sind null. Nur Long-Positionen; die planmäßige Rangfolge ersetzt die bisherige Auswahl, ohne separaten Stopp oder Gewinnziel.

Monatlich an der ersten geeigneten synchronen abgeschlossenen Kerze.

```text
score = C_d / C_d[-RocLength] - 1; eligible: score > 0 AND C_d > SMA(C_d, SmaPeriod)
selected = top(TopN, eligible); empty_selection => cash
```

Alle unterschiedlichen Eingaben benötigen abgeschlossene Kerzen mit gleicher Eröffnungszeit. C_d ist der letzte Schluss eines früheren UTC-Tages; der aktuelle Tag fehlt in historischen Scores. Gleichstände werden nach ID geordnet. Capital ist das feste Bruttobudget in gemeinsamer Kurswährung; MinTradeUsd erfordert USD-kompatible Preise. Zielmengen werden auf native Schritte abgerundet. Kleine Anpassungen entfallen, vollständige Schließungen umgehen das Minimum, Verkäufe kommen vor Käufen. Tatsächliche Ausführungen und alle offenen Orderteile werden berücksichtigt.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `RocLength` | `14` |
| `SmaPeriod` | `30` |
| `CandleType` | `15 min` |
| `Universe` | `[]` |
| `TopN` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Daten und Ausführung

[C#](CS/AssetClassMomentumRotationalStrategy.cs) · [Python](PY/asset_class_momentum_rotational_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
