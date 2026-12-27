# Smart-Faktoren-Momentum-Markt-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

Capital wird gleichmäßig auf die gewählten Spitzenwerte verteilt, alle anderen Ziele sind null. Nur Long-Positionen; die planmäßige Rangfolge ersetzt die bisherige Auswahl, ohne separaten Stopp oder Gewinnziel.

Täglich; Signale verwenden nur Schlusskurse früherer Tage.

```text
market_momentum = C_d(Security) / C_d(Security)[-SlowPeriod] - 1
factor_momentum = mean(C_d(factor) / C_d(factor)[-FastPeriod] - 1 for factor in FactorUniverse)
L(Security): market_momentum > 0 AND factor_momentum > 0; X_L otherwise
Security target = floor(Capital / current_price / VolumeStep) * VolumeStep; FactorUniverse targets = 0
```

Alle unterschiedlichen Eingaben benötigen abgeschlossene Kerzen mit gleicher Eröffnungszeit. C_d ist der letzte Schluss eines früheren UTC-Tages; der aktuelle Tag fehlt in historischen Scores. Gleichstände werden nach ID geordnet. Capital ist das feste Bruttobudget in gemeinsamer Kurswährung; MinTradeUsd erfordert USD-kompatible Preise. Zielmengen werden auf native Schritte abgerundet. Kleine Anpassungen entfallen, vollständige Schließungen umgehen das Minimum, Verkäufe kommen vor Käufen. Tatsächliche Ausführungen und alle offenen Orderteile werden berücksichtigt.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `FastPeriod` | `8` |
| `SlowPeriod` | `24` |
| `CandleType` | `5 min` |
| `FactorUniverse` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Daten und Ausführung

[C#](CS/SmartFactorsMomentumMarketStrategy.cs) · [Python](PY/smart_factors_momentum_market_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
