# Bollinger Winner Lite-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
middle = SMA(C, BBLength); lower/upper = middle +/- BBMultiplier * SD_population(C, BBLength)
body_percent = 100 * abs(C - O) / (H - L); H == L => body_percent = 0
L: C < lower AND body_percent > CandlePercent; S: ShowShort AND C > upper AND body_percent > CandlePercent
X_L: C >= middle; X_S: C <= middle
```

Neue abgeschlossene Kerzen werden nach vollständigem Aufwärmen ausgewertet. SMA und Populationsstandardabweichung enthalten den aktuellen Schluss; EMA beginnt mit SMA, ATR/RSI nutzen Wilder. Orders bringen die tatsächliche Position auf +Volume, -Volume oder null. Doppelte Zeitstempel und offene Orders erzeugen keine Doppelaufträge.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `CandleType` | `5 min` |
| `BBLength` | `20` |
| `BBMultiplier` | `2` |
| `CandlePercent` | `30` |
| `ShowShort` | `false` |
| `CooldownBars` | `10` |

## Daten und Ausführung

[C#](CS/BollingerWinnerLiteStrategy.cs) · [Python](PY/bollinger_winner_lite_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
