# Parabolic SAR RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
s=SAR(SarAccelerationFactor,SarMaxAccelerationFactor); r=RSI(RsiPeriod)
div=divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C > s AND r < RsiOverbought
S_entry: div < 0 AND C < s AND r > RsiOversold
X_L: C < s OR r >= RsiOverbought
X_S: C > s OR r <= RsiOversold
```

Die Divergenz vergleicht zwei vorherige disjunkte Fenster mit je DivergenceLookback Kerzen ohne die aktuelle Kerze. Ein tieferes Preistief mit höherem Oszillatorwert an diesem Tief ist bullisch; ein höheres Hoch mit niedrigerem Oszillatorwert ist bärisch. Bei Gleichstand gilt das frühere Extrem; die bullische Divergenz hat Vorrang.

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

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
| `SarAccelerationFactor` | `0.02m` |
| `SarMaxAccelerationFactor` | `0.2m` |
| `RsiPeriod` | `14` |
| `RsiOversold` | `30m` |
| `RsiOverbought` | `70m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Quellcode

[C#](CS/ParabolicSarRsiDivergenceStrategy.cs) | [Python](PY/parabolic_sar_rsi_divergence_strategy.py)
