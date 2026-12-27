# ADX Sentiment Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Der ADX filtert schwache Trends. Die Kreuzung von +DI und −DI muss zur Änderung der veröffentlichten Stimmung über SentimentPeriod passen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
a,+DI,-DI=ADX(AdxPeriod); s=published Sentiment
m=s[t]-s[t-SentimentPeriod]

L_entry: a >= AdxThreshold AND +DI[t-1] <= -DI[t-1] AND +DI > -DI AND m > 0
S_entry: a >= AdxThreshold AND +DI[t-1] >= -DI[t-1] AND +DI < -DI AND m < 0
X_L: a < 20 OR m < 0
X_S: a < 20 OR m > 0
```

SignalHistoryFile muss die folgende CSV-Kopfzeile verwenden. PublishedAt ist UTC im .NET-O-Format mit sieben Nachkommastellen und Z. Zulässig ist die letzte Veröffentlichung bis OpenTime, höchstens SignalMaxAge alt. Sentiment liegt in [-1,1], IV ist positiv, OI und Put/Call-Verhältnisse sind nicht negativ. Ungültige oder doppelte Instrument/Publikations-Paare verhindern den Start. Fehlende oder veraltete Daten sperren Einstiege und schließen Bestände; Faktoren werden nicht aus OHLC simuliert.

```csv
PublishedAt,SecurityId,Sentiment
```

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`CooldownBars`

Der lokale Schutz berechnet die Schwellen vom Ausführungskurs aus, überwacht Geld- und Briefkurs und schließt die gesamte Position per Marktorder. Der Ausführungskurs kann vom Auslösekurs abweichen.

```text
SL = StopLoss %
TP = 2%
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `SentimentPeriod` | `5` |
| `StopLoss` | `2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Quellcode

[C#](CS/AdxSentimentMomentumStrategy.cs) | [Python](PY/adx_sentiment_momentum_strategy.py)
