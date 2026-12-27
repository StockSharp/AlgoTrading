# Hull MA Volatility Contraction

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
h=Hull(C,HmaPeriod); a=ATR(AtrPeriod)
squeeze = a < SMA(a,AtrPeriod)-VolatilityContractionFactor*SD(a,AtrPeriod)

L_entry: h > h[t-1] AND squeeze
S_entry: h < h[t-1] AND squeeze
X_L: h < h[t-1]
X_S: h > h[t-1]
```

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = 2 %
TP = 2 %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `HmaPeriod` | `9` |
| `AtrPeriod` | `14` |
| `VolatilityContractionFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Quellcode

[C#](CS/HullMaVolatilityContractionStrategy.cs) | [Python](PY/hull_ma_volatility_contraction_strategy.py)
