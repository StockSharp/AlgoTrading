# VWAP Stochastic Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
p=cumulative VWAP((H+L+C)/3,V); a=ADX(AdxPeriod)
Kraw=100*(C-lowest(L,StochPeriod))/(highest(H,StochPeriod)-lowest(L,StochPeriod))
K=SMA(Kraw,KPeriod); D=SMA(K,DPeriod)
div=divergence(H,L,K,DivergenceLookback)

L_entry: a >= AdxThreshold AND div > 0 AND C < p
S_entry: a >= AdxThreshold AND div < 0 AND C > p
X_L: C >= p OR a < AdxExitThreshold OR K >= 80
X_S: C <= p OR a < AdxExitThreshold OR K <= 20
```

Die Divergenz vergleicht zwei vorherige disjunkte Fenster mit je DivergenceLookback Kerzen ohne die aktuelle Kerze. Ein tieferes Preistief mit höherem Oszillatorwert an diesem Tief ist bullisch; ein höheres Hoch mit niedrigerem Oszillatorwert ist bärisch. Bei Gleichstand gilt das frühere Extrem; die bullische Divergenz hat Vorrang.

VWAP akkumuliert typischen Preis × Volumen ab dem Start, ohne täglichen Neustart. Bei kumuliertem Volumen null ist kein Wert ausgebildet.

Vor dem Handel müssen beide Glättungsfenster K und D ausgebildet sein.

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Nach einer Signalorder blockiert SignalCooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`SignalCooldownBars`

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = 2 %
TP = 2 %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `AdxExitThreshold` | `20m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `4` |
| `StochPeriod` | `14` |
| `KPeriod` | `3` |
| `DPeriod` | `3` |
| `DivergenceLookback` | `5` |

## Quellcode

[C#](CS/VwapAdxTrendStrategy.cs) | [Python](PY/vwap_adx_trend_strategy.py)
