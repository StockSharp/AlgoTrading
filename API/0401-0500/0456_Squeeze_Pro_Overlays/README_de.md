# Squeeze Pro Overlays-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
BB = SMA(C, SqueezeLength) +/- BbMultiplier * SD_population(C, SqueezeLength)
KC(width) = EMA(C, SqueezeLength) +/- width * ATR(SqueezeLength)
widths = KeltnerNarrow < KeltnerMedium < KeltnerWide; LastSqueezeLevel = Narrow / Medium / Wide / None
release: previous_level != None AND current_level == None
L: release AND linear_regression_slope(C, SqueezeLength) > 0; S: release AND slope < 0
opposite_release => reverse_or_flat_during_entry_cooldown
```

Neue abgeschlossene Kerzen werden nach vollständigem Aufwärmen ausgewertet. SMA und Populationsstandardabweichung enthalten den aktuellen Schluss; EMA beginnt mit SMA, ATR/RSI nutzen Wilder. Orders bringen die tatsächliche Position auf +Volume, -Volume oder null. Doppelte Zeitstempel und offene Orders erzeugen keine Doppelaufträge.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `CandleType` | `30 min` |
| `SqueezeLength` | `20` |
| `CooldownBars` | `10` |
| `BbMultiplier` | `2` |
| `KeltnerNarrow` | `1` |
| `KeltnerMedium` | `1.5` |
| `KeltnerWide` | `2` |

## Daten und Ausführung

[C#](CS/SqueezeProOverlaysStrategy.cs) · [Python](PY/squeeze_pro_overlays_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
