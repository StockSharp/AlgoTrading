# Debug Console-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diagnosekonsole mit begrenztem Nachrichtenverlauf und Ausgabe von Strategiemeldungen im Protokoll.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Nur neue abgeschlossene Kerzen aktualisieren Ergebnisse. Unfertige, doppelte oder ältere Eingaben lassen den Zustand unverändert. C# und Python berechnen gleich; das Modul registriert keine Handelsorders.

```text
WriteMessage(text) writes to the strategy log and appends to retained console history
retain only the latest MaxMessages messages; dropping old history does not suppress log output
Evaluate(finished candle) writes UTC timestamp, state and OHLC once
IsIntrabarEnabled=false: active candles are ignored
IsIntrabarEnabled=true: active candle updates are logged too
duplicate or older finished candles are ignored
MessageCount/GetMessage expose retained history; reset clears it; no orders
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaxMessages` | `100` |
| `IsIntrabarEnabled` | `false` |

