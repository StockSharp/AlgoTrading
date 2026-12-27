# Donchian Hurst Exponent

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
n=HurstPeriod; path=sum(abs(C[j]-C[j-1])); range=max(C)-min(C)
FDI=clamp(1+log(path/range)/log(2*(n-1)),1,2); Hproxy=2-FDI
FDI=1.5 if path=0 OR range=0; mid=(U[t-1]+D[t-1])/2

L_entry: Hproxy > HurstThreshold AND C > U[t-1]
S_entry: Hproxy > HurstThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = StopLossPercent %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `DonchianPeriod` | `20` |
| `HurstPeriod` | `100` |
| `HurstThreshold` | `0.5m` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/DonchianHurstStrategy.cs) | [Python](PY/donchian_hurst_strategy.py)
