# Ichimoku Implied Volatility

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
T,K,A,B=Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
v=published ImpliedVolatility; active=v > SMA(v,IVPeriod)
bull=C>max(A,B) AND T>K AND active; bear=C<min(A,B) AND T<K AND active

L_entry: bull AND NOT bull[t-1]
S_entry: bear AND NOT bear[t-1]
X_L: C <= max(A,B) OR C < K
X_S: C >= min(A,B) OR C > K
```

A und B sind die verschobenen Senkou-Werte des StockSharp-Ichimoku-Indikators. Innerhalb der Wolke ist kein Einstieg zulässig.

SignalHistoryFile muss die folgende CSV-Kopfzeile verwenden. PublishedAt ist UTC im .NET-O-Format mit sieben Nachkommastellen und Z. Zulässig ist die letzte Veröffentlichung bis OpenTime, höchstens SignalMaxAge alt. Sentiment liegt in [-1,1], IV ist positiv, OI und Put/Call-Verhältnisse sind nicht negativ. Ungültige oder doppelte Instrument/Publikations-Paare verhindern den Start. Fehlende oder veraltete Daten sperren Einstiege und schließen Bestände; Faktoren werden nicht aus OHLC simuliert.

```csv
PublishedAt,SecurityId,ImpliedVolatility
```

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`CooldownBars`

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `IVPeriod` | `20` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Quellcode

[C#](CS/IchimokuWithImpliedVolatilityStrategy.cs) | [Python](PY/ichimoku_implied_volatility_strategy.py)
