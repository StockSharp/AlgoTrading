# Adaptive Bollinger Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
a=ATR(AtrPeriod); fast=a >= cumulative mean(formed a)
B=Bollinger(C,MinBollingerPeriod,MaxBollingerDeviation) if fast
B=Bollinger(C,MaxBollingerPeriod,MinBollingerDeviation) otherwise

L_entry: C > B.upper
S_entry: C < B.lower
X_L: C <= B.middle
X_S: C >= B.middle
```

Neue Einstiege erfordern eine leere Position. Bei bestehender Position haben Ausstiege Vorrang. Eine Marktorder passt den tatsächlich ausgeführten Bestand auf +Volume, -Volume oder null an; offene Orders blockieren weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`CooldownBars`

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = 1 %
TP = 2 %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `MinBollingerPeriod` | `10` |
| `MaxBollingerPeriod` | `30` |
| `MinBollingerDeviation` | `1.5m` |
| `MaxBollingerDeviation` | `2.5m` |
| `AtrPeriod` | `14` |
| `CooldownBars` | `6` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/AdaptiveBollingerBreakoutStrategy.cs) | [Python](PY/adaptive_bollinger_breakout_strategy.py)
