# Covid-Statistik-Tracker-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategie, die auf der Wachstumsrate bestätigter COVID-19-Fälle handelt.
Die Strategie verkauft, wenn das Fallwachstum beschleunigt, und kauft, wenn das Wachstum sich verlangsamt.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

Externe Beobachtungen müssen ausdrücklich bereitgestellt werden. Mechaniktests mit BTC/TON bestätigen weder wirtschaftliche Bedeutung noch Rendite dieser Reihen. Fehlende oder zukünftige Daten werden nicht durch Handelspreise ersetzt.

```text
PublishCases(region, publishedUtc, cumulativeCases) supplies external observations
publications for each region must increase in time, with nondecreasing nonnegative cases
only Region observations with publishedUtc <= candle.OpenTime are visible
L = Lookback; require 2*L+1 visible observations
growth = (cases[-1]-cases[-1-L]) / (cases[-1-L]-cases[-1-2*L])
zero denominator or insufficient publications => no signal
growth < 1 => target +Volume; growth > 1 => target -Volume; growth == 1 => hold
market OHLC is execution data only; no automatic COVID download or price proxy
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `5 Minutes` |
| `Region` | `"US"` |
| `Lookback` | `2` |
