# Hull MA Volume Spike

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
h = Hull(C,HmaPeriod)
spike = V >= SMA(V,VolumeAvgPeriod)+VolumeThresholdFactor*SD(V,VolumeAvgPeriod)

L_entry: h > h[t-1] AND spike
S_entry: h < h[t-1] AND spike
X_L: h < h[t-1]
X_S: h > h[t-1]
```

Neue Einstiege erfordern eine leere Position. Bei bestehender Position haben Ausstiege Vorrang. Eine Marktorder passt den tatsächlich ausgeführten Bestand auf +Volume, -Volume oder null an; offene Orders blockieren weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`CooldownBars`

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = StopLossPercent %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `HmaPeriod` | `9` |
| `VolumeAvgPeriod` | `20` |
| `VolumeThresholdFactor` | `2m` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/HullMaWithVolumeSpikeStrategy.cs) | [Python](PY/hull_ma_volume_spike_strategy.py)
