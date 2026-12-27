# Crypto MVRV ZScore-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie wendet das MVRV Z-Score-Konzept an, um Extremwerte zwischen Marktwert und realisiertem Wert zu erkennen.
Positionen werden eröffnet, wenn der Spread-Z-Score vordefinierte Schwellenwerte kreuzt, und bei entgegengesetzten Kreuzungen geschlossen.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

Externe Beobachtungen müssen ausdrücklich bereitgestellt werden. Mechaniktests mit BTC/TON bestätigen weder wirtschaftliche Bedeutung noch Rendite dieser Reihen. Fehlende oder zukünftige Daten werden nicht durch Handelspreise ersetzt.

```text
RealizedValueSecurity must explicitly identify a distinct external realized-value series
both input closes must share the same finished UTC candle timestamp; missing pairs are discarded
spread = market.Close - realizedValue.Close
window = last ZScoreCalculationPeriod synchronized spreads
z = (spread - mean(window)) / populationStandardDeviation(window)
zero deviation clears previous z and produces no signal
previousZ <= LongEntryThreshold and z > LongEntryThreshold => long signal
previousZ >= ShortEntryThreshold and z < ShortEntryThreshold => short signal
TradeDirection=null: target +Volume/-Volume; Buy/Sell permits that entry direction
an opposite forbidden-entry signal still closes an existing position
default 252 daily pairs require an external dataset with sufficient history
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Days` |
| `ZScoreCalculationPeriod` | `252` |
| `LongEntryThreshold` | `0.382` |
| `ShortEntryThreshold` | `-0.382` |
| `TradeDirection` | `null` |
| `RealizedValueSecurity` | `null` |
