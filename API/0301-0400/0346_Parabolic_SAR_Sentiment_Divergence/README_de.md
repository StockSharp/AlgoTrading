# Parabolic SAR Sentiment Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
s=SAR(StartAf,MaxAf); div=divergence(H,L,published Sentiment,DivergenceLookback)
best=max(closed C since fill) for long; min(closed C since fill) for short

L_entry: div > 0 AND C > s
S_entry: div < 0 AND C < s
X_L: C < s OR C <= 0.98*best OR C >= 1.02*E
X_S: C > s OR C >= 1.02*best OR C <= 0.98*E
```

Die Divergenz vergleicht zwei vorherige disjunkte Fenster mit je DivergenceLookback Kerzen ohne die aktuelle Kerze. Ein tieferes Preistief mit höherem Oszillatorwert an diesem Tief ist bullisch; ein höheres Hoch mit niedrigerem Oszillatorwert ist bärisch. Bei Gleichstand gilt das frühere Extrem; die bullische Divergenz hat Vorrang.

SignalHistoryFile muss die folgende CSV-Kopfzeile verwenden. PublishedAt ist UTC im .NET-O-Format mit sieben Nachkommastellen und Z. Zulässig ist die letzte Veröffentlichung bis OpenTime, höchstens SignalMaxAge alt. Sentiment liegt in [-1,1], IV ist positiv, OI und Put/Call-Verhältnisse sind nicht negativ. Ungültige oder doppelte Instrument/Publikations-Paare verhindern den Start. Fehlende oder veraltete Daten sperren Einstiege und schließen Bestände; Faktoren werden nicht aus OHLC simuliert.

```csv
PublishedAt,SecurityId,Sentiment
```

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`CooldownBars`

Der nachgezogene 2%-Stopp und das 2%-Gewinnziel werden am Kerzenschluss geprüft und am Markt ausgeführt. Die Referenz startet beim tatsächlichen Einstieg und folgt nur günstigen Schlusskursen. Es gibt keine native Schutzorder innerhalb der Kerze.

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `StartAf` | `0.02m` |
| `MaxAf` | `0.2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |
| `DivergenceLookback` | `5` |

## Quellcode

[C#](CS/ParabolicSarSentimentDivergenceStrategy.cs) | [Python](PY/parabolic_sar_sentiment_divergence_strategy.py)
