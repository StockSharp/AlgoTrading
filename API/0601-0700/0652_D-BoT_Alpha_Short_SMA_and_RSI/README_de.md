# D-BoT Alpha Short SMA und RSI-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Short-Strategie, die verkauft, wenn der RSI einen Schwellenwert von unten kreuzt, während der Preis unterhalb eines einfachen gleitenden Durchschnitts bleibt. Ein Trailing Stop folgt neuen Tiefs und Positionen werden geschlossen, wenn der RSI Stop- oder Take-Profit-Niveaus erreicht.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

RSI verwendet Wilder-Glättung. Manuelle Trailing-Ausstiege prüfen fertige Schlusskurse und senden danach eine Marketorder. Zeitpunkt und Ausführungspreis unterscheiden sich von einem Intrabar-Stopp.

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close < S => target -Volume
lowClose = min(actualEntryFill, subsequent finished closes)
held short: R >= StopRsi OR R <= TakeProfitRsi OR Close >= lowClose*(1+TrailPercent/100) => target 0
the trailing level follows finished closes; this is a market exit after bar completion
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `80` |
| `TakeProfitRsi` | `30` |
| `TrailPercent` | `1` |
