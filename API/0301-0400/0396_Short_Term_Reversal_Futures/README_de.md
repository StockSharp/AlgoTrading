# Kurzfristige Umkehr-Strategie für Futures

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

Die K höchsten Scores werden gekauft, die K niedrigsten leerverkauft; je Position gilt Capital/(2K). Gruppen überlappen nicht, bei vollständigem Gleichstand ist das Ziel null.

Standardmäßig bleiben die Positionen bis zur nächsten Umschichtung bestehen. Ein positiver `StopMultiplier` aktiviert je Position einen Stopp. Der Abstand ergibt sich aus dem Faktor mal der mittleren absoluten Änderung der Tagesschlusskurse über `LookbackPeriod` abgeschlossene Tagesintervalle. Schließt eine Kerze um mindestens diesen Abstand gegen die Position, gemessen am mittleren Ausführungspreis, wird nur diese Position per Marktorder bis zur nächsten Rangfolge geschlossen. Bei Faktor oder Abstand null ist der Stopp deaktiviert.

Täglich; Signale verwenden nur Schlusskurse früherer Tage.

```text
score = -(C_d / C_d[-LookbackPeriod] - 1); L = top(K, score); S = bottom(K, score)
```

Alle unterschiedlichen Eingaben benötigen abgeschlossene Kerzen mit gleicher Eröffnungszeit. C_d ist der letzte Schluss eines früheren UTC-Tages; der aktuelle Tag fehlt in historischen Scores. Gleichstände werden nach ID geordnet. Capital ist das feste Bruttobudget in gemeinsamer Kurswährung; MinTradeUsd erfordert USD-kompatible Preise. Zielmengen werden auf native Schritte abgerundet. Kleine Anpassungen entfallen, vollständige Schließungen umgehen das Minimum, Verkäufe kommen vor Käufen. Tatsächliche Ausführungen und alle offenen Orderteile werden berücksichtigt.

`C_d[-n]` ist der Schlusskurs n Sitzungen vor `C_d`. Der Wert eines linearen Futures-Kontrakts ist der aktuelle Kurs mal `Security.Multiplier` (bei fehlender Angabe 1). Das Budget je Position wird durch diesen Wert geteilt und die Menge auf den nächsten Volumenschritt abgerundet. Für `MinTradeUsd` gilt derselbe Multiplikator.

## Standardparameter

| Parameter | Standard |
|---|---|
| `LookbackPeriod` | `5` |
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |
| `StopMultiplier` | `0` |

## Daten und Ausführung

[C#](CS/ShortTermReversalFuturesStrategy.cs) · [Python](PY/short_term_reversal_futures_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
