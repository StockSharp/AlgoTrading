# Bober XM Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Das Keltner-Zentrum ist `EMA(close, EmaPeriod)`, die Grenzen sind `center ± KeltnerMultiplier × WilderATR(AtrPeriod)`. Alle Fenster einschließlich des zweistufigen Wilder-ADX müssen vollständig sein. Bei ADX strikt über `AdxThreshold` setzt ein Schluss über oberem Kanal und `WMA(WmaPeriod)` das Ziel `+Volume`; unter unterem Kanal und WMA gilt `−Volume`.

OBV addiert Volumen bei steigendem Schluss, subtrahiert bei fallendem und bleibt sonst gleich. Die SMA über `ObvMaPeriod` schließt den aktuellen Wert ein. Solange ADX über der Schwelle bleibt, schließt Long vollständig bei OBV unter der SMA, Short bei OBV darüber. Diese Ausstiege haben Vorrang vor einer neuen Richtung. Native `StopLossPercent`-Absicherung nutzt tatsächliche Einstiegsausführungen und Marktausstiege; null deaktiviert den Stopp.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `10` |
| `KeltnerMultiplier` | `1.5` |
| `WmaPeriod` | `15` |
| `ObvMaPeriod` | `22` |
| `AdxPeriod` | `60` |
| `AdxThreshold` | `35` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:05:00` |
