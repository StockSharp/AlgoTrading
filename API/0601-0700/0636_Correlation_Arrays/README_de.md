# Korrelationsarrays-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie berechnet eine gleitende Korrelationsmatrix für bis zu sechs Wertpapiere. Sie protokolliert Korrelationsniveaus mithilfe konfigurierbarer Schwellenwerte, um die Beziehungen zwischen Vermögenswerten zu bewerten. Die Strategie dient nur der Analyse und führt keine Trades durch.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Nur neue abgeschlossene Kerzen aktualisieren Ergebnisse. Unfertige, doppelte oder ältere Eingaben lassen den Zustand unverändert. C# und Python berechnen gleich; das Modul registriert keine Handelsorders.

```text
at most 6 distinct securities; default empty selection = strategy.Security
accept only new finished candles for each security
a matrix row requires all selected securities at exactly the same UTC open time
window = last LookbackPeriod complete rows of raw closes (no forward fill)
rho(X,Y) = sum((X-mean(X))*(Y-mean(Y))) / sqrt(sum((X-mean(X))^2)*sum((Y-mean(Y))^2))
constant column or insufficient rows => undefined (null)
levels: rho >= PositiveStrong/Medium/Weak => +3/+2/+1
        rho <= NegativeStrong/Medium/Weak => -3/-2/-1; otherwise 0
publish correlation, signed strength and SnapshotTime; no orders
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `5 Minutes` |
| `LookbackPeriod` | `100` |
| `PositiveWeak` | `0.3` |
| `PositiveMedium` | `0.5` |
| `PositiveStrong` | `0.7` |
| `NegativeWeak` | `-0.3` |
| `NegativeMedium` | `-0.5` |
| `NegativeStrong` | `-0.7` |
| `Securities` | `[]` |
