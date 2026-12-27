# Januar-Barometer-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
JanuaryReturn = last_January_close / first_January_open - 1
February: JanuaryReturn > 0 => Security; otherwise => CashSecurityId
January AND last_weekday_of_December => CashSecurityId; CashSecurityId == null => cash
target = existing_selected_quantity OR floor(Capital / price / VolumeStep) * VolumeStep
```

Alle unterschiedlichen Eingaben benötigen abgeschlossene Kerzen mit gleicher Eröffnungszeit. C_d ist der letzte Schluss eines früheren UTC-Tages; der aktuelle Tag fehlt in historischen Scores. Gleichstände werden nach ID geordnet. Capital ist das feste Bruttobudget in gemeinsamer Kurswährung; MinTradeUsd erfordert USD-kompatible Preise. Zielmengen werden auf native Schritte abgerundet. Kleine Anpassungen entfallen, vollständige Schließungen umgehen das Minimum, Verkäufe kommen vor Käufen. Tatsächliche Ausführungen und alle offenen Orderteile werden berücksichtigt.

UTC-Daten folgen Montag–Freitag ohne Börsenfeiertagsfeed. Ausgeführt wird an der ersten verfügbaren abgeschlossenen Kerze im Intervall; eine Tageskerze erlaubt keine rückwirkende Order zur Eröffnung. Die Einstiegsmenge bleibt erhalten und wird außerhalb vollständig geschlossen. Größe nach Capital und nativen Schritten, ohne separaten Stopp oder Gewinnziel.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `CandleType` | `5 min` |
| `CashSecurityId` | `null` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Daten und Ausführung

[C#](CS/JanuaryBarometerStrategy.cs) · [Python](PY/january_barometer_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
