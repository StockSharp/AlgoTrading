# Tendency EMA + RSI-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
A/B/Cema = EMA(C, EmaALength/EmaBLength/EmaCLength); rsi = RSI(C, RsiLength)
L: IsLongEnabled AND A crosses above B AND A > Cema AND B > Cema AND C > O
S: IsShortEnabled AND A crosses below B AND A < Cema AND B < Cema AND C < O
X_L: rsi > 70; X_S: rsi < 30; exits take priority
ProfitBars > 0 AND held_bars >= ProfitBars AND (C - actual_average_entry) * position_sign > 0 => X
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
| `RsiLength` | `14` |
| `EmaALength` | `10` |
| `EmaBLength` | `20` |
| `EmaCLength` | `100` |
| `CooldownBars` | `10` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |
| `ProfitBars` | `0` |

## Daten und Ausführung

[C#](CS/TendencyEmaRsiStrategy.cs) · [Python](PY/tendency_ema_rsi_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
