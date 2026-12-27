# Strategie Daily Play Ace Spectrum
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategie, die die TradingView-Studie "Day Play Ace Spectrum" nachbildet, indem Linien zwischen vergangenen Eröffnungspreisen gezeichnet werden. Sie enthält keine Handelsregeln und dient ausschließlich der Visualisierung.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Nur neue abgeschlossene Kerzen aktualisieren Ergebnisse. Unfertige, doppelte oder ältere Eingaben lassen den Zustand unverändert. C# und Python berechnen gleich; das Modul registriert keine Handelsorders.

```text
retain the latest LookbackPeriod finished candle open times and opening prices
each new finished candle connects every retained previous open to its current open
left endpoint = (previous OpenTime, previous OpenPrice)
right endpoint = (current OpenTime, current OpenPrice)
LineCount, GetStartTime/Price and EndTime/Price expose the current bounded geometry
an attached StockSharp chart receives the line endpoints; no chart is required for calculation
active, duplicate and older candles leave geometry unchanged; no orders
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Days` |
| `LookbackPeriod` | `20` |

