# Donchian Sentiment Spike

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Ein Schlusskurs außerhalb des vorherigen Donchian-Kanals erfordert einen ungewöhnlichen Ausschlag des veröffentlichten Stimmungswerts in derselben Richtung.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
s=published Sentiment; mu=SMA(s,SentimentPeriod); sigma=SD(s,SentimentPeriod)
mid=(U[t-1]+D[t-1])/2

L_entry: C > U[t-1] AND s > mu+SentimentMultiplier*sigma
S_entry: C < D[t-1] AND s < mu-SentimentMultiplier*sigma
X_L: C < mid OR s < 0
X_S: C > mid OR s > 0
```

SignalHistoryFile muss die folgende CSV-Kopfzeile verwenden. PublishedAt ist UTC im .NET-O-Format mit sieben Nachkommastellen und Z. Zulässig ist die letzte Veröffentlichung bis OpenTime, höchstens SignalMaxAge alt. Sentiment liegt in [-1,1], IV ist positiv, OI und Put/Call-Verhältnisse sind nicht negativ. Ungültige oder doppelte Instrument/Publikations-Paare verhindern den Start. Fehlende oder veraltete Daten sperren Einstiege und schließen Bestände; Faktoren werden nicht aus OHLC simuliert.

```csv
PublishedAt,SecurityId,Sentiment
```

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der lokale Schutz berechnet die Schwellen vom Ausführungskurs aus, überwacht Geld- und Briefkurs und schließt die gesamte Position per Marktorder. Der Ausführungskurs kann vom Auslösekurs abweichen.

```text
SL = StopLoss %
TP = 2%
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `DonchianPeriod` | `20` |
| `SentimentPeriod` | `20` |
| `SentimentMultiplier` | `2m` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Quellcode

[C#](CS/DonchianWithSentimentSpikeStrategy.cs) | [Python](PY/donchian_with_sentiment_spike_strategy.py)
