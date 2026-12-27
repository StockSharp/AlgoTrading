# Crypto-Volatilität Bitcoin-Korrelation
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie eröffnet eine Long-Position, wenn die Bitcoin-Volatilität zusammen mit dem BVOL7D-Index steigt und der Preis über seiner EMA notiert. Sie schließt, wenn der Preis wieder unter die EMA fällt.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

Externe Beobachtungen müssen ausdrücklich bereitgestellt werden. Mechaniktests mit BTC/TON bestätigen weder wirtschaftliche Bedeutung noch Rendite dieser Reihen. Fehlende oder zukünftige Daten werden nicht durch Handelspreise ersetzt.

```text
VolatilitySecurity must explicitly supply BVOL7D (or the declared external volatility series)
both securities must have finished candles at exactly the same UTC timestamp
VIXFix = 100*(highest(market.Close,VixFixLength)-market.Low)/highest(market.Close,VixFixLength)
E = EMA(market.Close,EmaLength), seeded by SMA
flat and VIXFix > previousVIXFix and external.Close > previousExternalClose and market.Close > E => target +Volume
held long and market.Close < E => target 0
no short entry; no implicit price substitute for the external index
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Minutes` |
| `VixFixLength` | `22` |
| `EmaLength` | `50` |
| `VolatilitySecurity` | `null` |
