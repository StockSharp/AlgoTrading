# Alpha RSI Breakout-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Verwendet SMA und RSI, um RSI-Kreuzungen über einem Schwellenwert zu erfassen, wenn der Preis über der SMA liegt. Der Trailing Stop aktiviert sich, nachdem der RSI ein Take-Profit-Niveau erreicht. Ausstieg bei RSI-Stop-Loss, Erreichen des Take-Profits oder Trailing Stop.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

RSI verwendet Wilder-Glättung. Manuelle Trailing-Ausstiege prüfen fertige Schlusskurse und senden danach eine Marketorder. Zeitpunkt und Ausführungspreis unterscheiden sich von einem Intrabar-Stopp.

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close > S => target +Volume
highClose = max(actualEntryFill, subsequent finished closes)
R < StopRsi => target 0
R >= TakeProfitRsi: if trailing disabled, target 0; otherwise arm the trailing exit
armed trailing and Close <= highClose*(1-TrailPercent/100) => target 0
manual exits are evaluated after finished candles; no intrabar stop execution is claimed
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `40` |
| `TakeProfitRsi` | `75` |
| `TrailPercent` | `1` |
| `IsTrailingEnabled` | `true` |
