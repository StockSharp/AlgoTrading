# MACD Adaptive Histogram

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
h = MACD(FastPeriod, SlowPeriod) - EMA(MACD, SignalPeriod)
mu = SMA(h, HistogramAvgPeriod); sigma = SD(h, HistogramAvgPeriod)

L_entry: sigma > 0 AND h > 0 AND h >= mu + StdDevMultiplier*sigma
S_entry: sigma > 0 AND h < 0 AND h <= mu - StdDevMultiplier*sigma
X_L: h <= mu
X_S: h >= mu
```

Neue Einstiege erfordern eine leere Position. Bei bestehender Position haben Ausstiege Vorrang. Eine Marktorder passt den tatsächlich ausgeführten Bestand auf +Volume, -Volume oder null an; offene Orders blockieren weitere Aufträge.

Nach einer Signalorder sperrt die Pause Einstiege und Signalausstiege für die eingestellte Zahl nachfolgender ausgebildeter Werte. Der native Schutz bleibt aktiv.

`CooldownBars`

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = StopLossPercent %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `FastPeriod` | `12` |
| `SlowPeriod` | `26` |
| `SignalPeriod` | `9` |
| `HistogramAvgPeriod` | `20` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `16` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Quellcode

[C#](CS/MacdAdaptiveHistogramStrategy.cs) | [Python](PY/macd_adaptive_histogram_strategy.py)
