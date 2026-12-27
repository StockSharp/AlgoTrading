# RSI Option Open Interest

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Ein neuer Anstieg des offenen Interesses an Calls und ein RSI-Rückgang unter 35 lösen einen Kauf aus. Für eine Shortposition müssen das offene Interesse an Puts sprunghaft steigen und der RSI die 65 überschreiten.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
r=RSI(RsiPeriod); c,p=published CallOpenInterest,PutOpenInterest
call=c>SMA(c,OiPeriod)+OiDeviationFactor*SD(c,OiPeriod)
put=p>SMA(p,OiPeriod)+OiDeviationFactor*SD(p,OiPeriod)

L_entry: r[t-1] >= 35 AND r < 35 AND call AND NOT call[t-1]
S_entry: r[t-1] <= 65 AND r > 65 AND put AND NOT put[t-1]
X_L: r >= 52
X_S: r <= 48
```

SignalHistoryFile muss die folgende CSV-Kopfzeile verwenden. PublishedAt ist UTC im .NET-O-Format mit sieben Nachkommastellen und Z. Zulässig ist die letzte Veröffentlichung bis OpenTime, höchstens SignalMaxAge alt. Sentiment liegt in [-1,1], IV ist positiv, OI und Put/Call-Verhältnisse sind nicht negativ. Ungültige oder doppelte Instrument/Publikations-Paare verhindern den Start. Fehlende oder veraltete Daten sperren Einstiege und schließen Bestände; Faktoren werden nicht aus OHLC simuliert.

```csv
PublishedAt,SecurityId,CallOpenInterest,PutOpenInterest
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
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `OiPeriod` | `20` |
| `OiDeviationFactor` | `2m` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Quellcode

[C#](CS/RsiWithOptionOpenInterestStrategy.cs) | [Python](PY/rsi_with_option_open_interest_strategy.py)
