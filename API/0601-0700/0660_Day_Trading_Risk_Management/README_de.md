# Day-Trading-Strategie mit Risikomanagement
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie geht long, wenn die schnelle EMA die langsame EMA von unten kreuzt, während der RSI unterhalb des Überkauft-Niveaus liegt. Sie geht short, wenn die schnelle EMA die langsame EMA von oben kreuzt, während der RSI oberhalb des Überverkauft-Niveaus liegt. Das Risikomanagement verwendet feste Take-Profit- und Stop-Loss-Prozentwerte.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

Native Schutzregeln werden bei Preisaktualisierungen anhand tatsächlicher Ausführungen geprüft. Einstiegsfilter verhindern keine Schutzausstiege. Null deaktiviert die jeweilige optionale Schutzfunktion.

```text
F = EMA(Close,FastEmaPeriod); S = EMA(Close,SlowEmaPeriod); R = WilderRSI(Close,RsiLength)
previousF <= previousS and F > S and R < RsiOverbought and Position <= 0 => target +Volume
previousF >= previousS and F < S and R > RsiOversold and Position >= 0 => target -Volume
no RSI confirmation => no entry
native TakeProfitPercent and StopLossPercent protect actual filled entries on price updates
protection is fixed percentage distance, without trailing
reversals order Volume + abs(actual opposing Position)
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Minutes` |
| `FastEmaPeriod` | `20` |
| `SlowEmaPeriod` | `50` |
| `RsiLength` | `14` |
| `RsiOverbought` | `70` |
| `RsiOversold` | `30` |
| `TakeProfitPercent` | `2` |
| `StopLossPercent` | `1` |
