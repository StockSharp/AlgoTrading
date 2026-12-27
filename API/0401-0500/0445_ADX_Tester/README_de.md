# ADX- und Regressionsmomentum-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
m = linear_regression_slope(C, MomentumLength); a = ADX(AdxLength)
m_peak: m[t-1] > m[t-2] AND m[t-1] > m; a_peak: a[t-1] > a[t-2] AND a[t-1] > a
L: a > AdxKeyLevel AND ((m_peak AND a < a[t-1]) OR (a_peak AND m[t-1] < 0 AND m > m[t-1]))
X_L: a < AdxKeyLevel OR (IsMomentumExitEnabled AND m_peak); exits take priority; S = disabled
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
| `AdxLength` | `14` |
| `AdxKeyLevel` | `20` |
| `CooldownBars` | `10` |
| `MomentumLength` | `20` |
| `IsMomentumExitEnabled` | `true` |

## Daten und Ausführung

[C#](CS/AdxTesterStrategy.cs) · [Python](PY/adx_tester_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
