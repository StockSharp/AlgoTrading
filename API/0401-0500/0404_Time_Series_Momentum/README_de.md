# Zeitreihen-Momentum-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

Monatlich an der ersten geeigneten synchronen abgeschlossenen Kerze.

```text
signal = sign(C_d / C_d[-MomentumPeriod] - 1)
sigma = SD_population(last VolPeriod daily returns) * sqrt(252)
scale = min(MaxLeverage, TargetVolatility / sigma); sigma == 0 => scale = 0
target_i = signal_i * floor((Capital / count(Universe)) * scale_i / current_price_i / VolumeStep_i) * VolumeStep_i
```

Alle unterschiedlichen Eingaben benötigen abgeschlossene Kerzen mit gleicher Eröffnungszeit. C_d ist der letzte Schluss eines früheren UTC-Tages; der aktuelle Tag fehlt in historischen Scores. Gleichstände werden nach ID geordnet. Capital ist das feste Bruttobudget in gemeinsamer Kurswährung; MinTradeUsd erfordert USD-kompatible Preise. Zielmengen werden auf native Schritte abgerundet. Kleine Anpassungen entfallen, vollständige Schließungen umgehen das Minimum, Verkäufe kommen vor Käufen. Tatsächliche Ausführungen und alle offenen Orderteile werden berücksichtigt.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `MomentumPeriod` | `20` |
| `VolPeriod` | `14` |
| `CandleType` | `30 min` |
| `Universe` | `[]` |
| `TargetVolatility` | `0.1` |
| `MaxLeverage` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Daten und Ausführung

[C#](CS/TimeSeriesMomentumStrategy.cs) · [Python](PY/time_series_momentum_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
