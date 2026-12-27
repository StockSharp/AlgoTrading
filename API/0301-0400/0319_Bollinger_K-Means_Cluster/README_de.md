# Bollinger K-Means Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
B = Bollinger(C,BollingerLength,BollingerDeviation)
f = [C, RSI(14)/100, V]; z = Lloyd3(f,KMeansHistoryLength)
buffer = max(0.1*ATR(14),PriceStep)

L_entry: C < B.lower-buffer AND z = -1
S_entry: C > B.upper+buffer AND z = +1
X_L: C > B.middle
X_S: C < B.middle
```

Lloyd3 ist echtes K-means mit drei Clustern über das vollständige gleitende Merkmalsfenster. Jedes Merkmal wird min-max-normalisiert; konstante Merkmale erhalten 0.5. Startzentren sind erste, mittlere und letzte Zeile nach Sortierung über feature0+feature1, dann feature2. Zuordnung nach quadrierter euklidischer Distanz und Mittelwertbildung laufen bis zur Stabilität oder 32 Iterationen; leere Cluster behalten ihr Zentrum. Das Cluster der letzten Zeile erhält nach derselben Zentrenreihenfolge niedrig=-1, mittel=0, hoch=+1.

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = 2 %
TP = 2 %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `BollingerLength` | `20` |
| `BollingerDeviation` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `KMeansHistoryLength` | `50` |

## Quellcode

[C#](CS/BollingerKMeansStrategy.cs) | [Python](PY/bollinger_kmeans_strategy.py)
