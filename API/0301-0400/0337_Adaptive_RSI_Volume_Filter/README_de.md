# Adaptive RSI Volume Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
w=clamp(ATR(AtrPeriod)/max(0.02*C,1),0,1)
r=RSI(MaxRsiPeriod)+(RSI(MinRsiPeriod)-RSI(MaxRsiPeriod))*w
active=V >= 0.9*SMA(V,VolumeLookback)

L_entry: active AND r <= 45-5*w
S_entry: active AND r >= 55+5*w
X_L: r >= 52
X_S: r <= 48
```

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
| `MinRsiPeriod` | `10` |
| `MaxRsiPeriod` | `20` |
| `AtrPeriod` | `14` |
| `VolumeLookback` | `20` |
| `CooldownBars` | `8` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/AdaptiveRsiVolumeStrategy.cs) | [Python](PY/adaptive_rsi_volume_strategy.py)
