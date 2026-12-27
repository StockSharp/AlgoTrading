# MACD Volume Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
h=MACD(FastMacdPeriod,SlowMacdPeriod)-EMA(MACD,MacdSignalPeriod)
spike=V > SMA(V,VolumePeriod)+VolumeDeviationFactor*SD(V,VolumePeriod)

L_entry: h > 0 AND spike
S_entry: h < 0 AND spike
X_L: h < 0
X_S: h > 0
```

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = 1 %
TP = 2 %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `FastMacdPeriod` | `12` |
| `SlowMacdPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `VolumePeriod` | `20` |
| `VolumeDeviationFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/MacdVolumeClusterStrategy.cs) | [Python](PY/macd_volume_cluster_strategy.py)
