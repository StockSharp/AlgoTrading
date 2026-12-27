# Strategie zur täglichen Leistungsanalyse
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Verfolgt die Performance nach Wochentag und Monatstag beim Handel von SuperTrend-Richtungswechseln.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

```text
A = WilderATR(AtrLength); basicU/L = (High+Low)/2 +/- AtrMultiplier*A
U = basicU if basicU < previousU or previousClose > previousU, else previousU
L = basicL if basicL > previousL or previousClose < previousL, else previousL
initial formed direction = bullish; initial formation alone does not trade
bearish -> bullish when Close > U: target +Volume
bullish -> bearish when Close < L: target -Volume
TradingView direction -1 means bullish, +1 bearish (downward sign change buys)
realizedGross = closedQuantity*(actualExitFill-weightedActualEntryFill)*positionSign
group gross price profit by UTC closing-fill weekday and day of month
fees, financing and contract multiplier are excluded; reset clears report totals
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Minutes` |
| `AtrLength` | `10` |
| `AtrMultiplier` | `3` |
