# Hull MA K-Means Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
h=Hull(C,HullPeriod); f=[(C/C[t-1]-1), RSI(RsiPeriod)/100,V]
z=Lloyd3(f,ClusterDataLength); distance=AtrMultiplier*ATR(AtrPeriod)[entry]

L_entry: h > h[t-1] AND z = +1
S_entry: h < h[t-1] AND z = -1
X_L: h < h[t-1] OR C <= E-distance
X_S: h > h[t-1] OR C >= E+distance
```

Lloyd3 ist echtes K-means mit drei Clustern über das vollständige gleitende Merkmalsfenster. Jedes Merkmal wird min-max-normalisiert; konstante Merkmale erhalten 0.5. Startzentren sind erste, mittlere und letzte Zeile nach Sortierung über feature0+feature1, dann feature2. Zuordnung nach quadrierter euklidischer Distanz und Mittelwertbildung laufen bis zur Stabilität oder 32 Iterationen; leere Cluster behalten ihr Zentrum. Das Cluster der letzten Zeile erhält nach derselben Zentrenreihenfolge niedrig=-1, mittel=0, hoch=+1.

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der ATR-Abstand wird beim Einstiegssignal fixiert. Der Stopp wird vom tatsächlichen mittleren Ausführungskurs gemessen, am Kerzenschluss geprüft und am Markt ausgeführt; er wird nicht nachgezogen. Es gibt kein Gewinnziel.

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `HullPeriod` | `9` |
| `ClusterDataLength` | `50` |
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2m` |

## Quellcode

[C#](CS/HullKMeansClusterStrategy.cs) | [Python](PY/hull_kmeans_cluster_strategy.py)
