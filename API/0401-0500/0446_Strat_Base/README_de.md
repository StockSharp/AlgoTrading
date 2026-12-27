# EMA-Kreuzungsstrategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
ema = EMA(C, EmaLength); L: IsLongEnabled AND C crosses above ema; S: IsShortEnabled AND C crosses below ema
X_L: C crosses below ema; X_S: C crosses above ema; enabled opposite entries reach the full opposite target
native take profit = TakeProfitPercent%; native stop loss = StopLossPercent%; zero disables each component
```

Neue abgeschlossene Kerzen werden nach vollständigem Aufwärmen ausgewertet. SMA und Populationsstandardabweichung enthalten den aktuellen Schluss; EMA beginnt mit SMA, ATR/RSI nutzen Wilder. Orders bringen die tatsächliche Position auf +Volume, -Volume oder null. Doppelte Zeitstempel und offene Orders erzeugen keine Doppelaufträge.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

Aktiver nativer Prozentschutz basiert auf dem tatsächlichen mittleren Ausführungskurs, überwacht Geld/Brief und schließt die ausgeführte Position vollständig am Markt. Auslöse- und Ausführungskurs können abweichen.

## Standardparameter

| Parameter | Standard |
|---|---|
| `CandleType` | `30 min` |
| `EmaLength` | `20` |
| `CooldownBars` | `10` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |

## Daten und Ausführung

[C#](CS/StratBaseStrategy.cs) · [Python](PY/strat_base_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
