# Supertrend RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
s = Supertrend(SupertrendPeriod,SupertrendMultiplier); r = RSI(RsiPeriod)
div = divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C > s AND r < 60
S_entry: div < 0 AND C < s AND r > 40
X_L: C < s OR r >= 60
X_S: C > s OR r <= 40
```

Die Divergenz vergleicht zwei vorherige disjunkte Fenster mit je DivergenceLookback Kerzen ohne die aktuelle Kerze. Ein tieferes Preistief mit höherem Oszillatorwert an diesem Tief ist bullisch; ein höheres Hoch mit niedrigerem Oszillatorwert ist bärisch. Bei Gleichstand gilt das frühere Extrem; die bullische Divergenz hat Vorrang.

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = 1 %
TP = 2 %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `SupertrendPeriod` | `10` |
| `SupertrendMultiplier` | `3.0m` |
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Quellcode

[C#](CS/SupertrendRsiDivergenceStrategy.cs) | [Python](PY/supertrend_rsi_divergence_strategy.py)
