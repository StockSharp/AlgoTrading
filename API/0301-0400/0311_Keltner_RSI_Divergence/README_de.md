# Keltner RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
p = EMA(C,EmaPeriod); a = ATR(AtrPeriod); r = RSI(RsiPeriod)
div = divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C <= p-AtrMultiplier*a+0.1*a
S_entry: div < 0 AND C >= p+AtrMultiplier*a-0.1*a
X_L: C >= p OR r >= 50
X_S: C <= p OR r <= 50
```

Die Divergenz vergleicht zwei vorherige disjunkte Fenster mit je DivergenceLookback Kerzen ohne die aktuelle Kerze. Ein tieferes Preistief mit höherem Oszillatorwert an diesem Tief ist bullisch; ein höheres Hoch mit niedrigerem Oszillatorwert ist bärisch. Bei Gleichstand gilt das frühere Extrem; die bullische Divergenz hat Vorrang.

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
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2m` |
| `RsiPeriod` | `14` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Quellcode

[C#](CS/KeltnerWithRsiDivergenceStrategy.cs) | [Python](PY/keltner_rsi_divergence_strategy.py)
