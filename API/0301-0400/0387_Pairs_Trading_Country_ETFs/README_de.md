# Pairs-Trading-Strategie mit Länder-ETFs

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
ratio = price_1 / price_2; z = (ratio - SMA(ratio, WindowLength)) / SD_population(ratio, WindowLength)
z <= -EntryThreshold => L1 + S2; z >= EntryThreshold => S1 + L2
X_pair: long_ratio AND z >= -ExitThreshold; short_ratio AND z <= ExitThreshold
X_pair: sum(position_i * (price_i - actual_average_entry_i)) <= -sum(abs(position_i) * actual_average_entry_i) * StopLoss / 100
budget_per_leg = Capital / 2; each pair exit closes both actual holdings
```

Alle unterschiedlichen Eingaben benötigen abgeschlossene Kerzen mit gleicher Eröffnungszeit. C_d ist der letzte Schluss eines früheren UTC-Tages; der aktuelle Tag fehlt in historischen Scores. Gleichstände werden nach ID geordnet. Capital ist das feste Bruttobudget in gemeinsamer Kurswährung; MinTradeUsd erfordert USD-kompatible Preise. Zielmengen werden auf native Schritte abgerundet. Kleine Anpassungen entfallen, vollständige Schließungen umgehen das Minimum, Verkäufe kommen vor Käufen. Tatsächliche Ausführungen und alle offenen Orderteile werden berücksichtigt.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `Security2Id` | `TONUSDT@BNBFT` |
| `WindowLength` | `24` |
| `EntryThreshold` | `1.4` |
| `ExitThreshold` | `0.35` |
| `CooldownBars` | `8` |
| `StopLoss` | `3` |
| `CandleType` | `4 h` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Daten und Ausführung

[C#](CS/PairsTradingCountryETFsStrategy.cs) · [Python](PY/pairs_trading_country_etfs_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
