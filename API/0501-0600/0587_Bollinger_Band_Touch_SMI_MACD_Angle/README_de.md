# Bollinger Band Touch with SMI and MACD Angle Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt nur Long mit Bollinger-Bändern einschließlich aktueller Kerze sowie Winkeln von echtem SMI und MACD-Histogramm. Über `SmiLength` gilt `D = close − (höchstes High + tiefstes Low) / 2`, `R = höchstes High − tiefstes Low`. Beide Reihen werden zweimal mit EMA über `SmiSignalLength` geglättet; SMI ist `200 × geglättetes D / geglättetes R`, bei Spanne null ebenfalls null. MACD-Histogramm ist `EMA(MacdFast) − EMA(MacdSlow)` abzüglich seiner `EMA(MacdSignal)`.

Jeder Winkel ist `atan(aktuell − vorher) × 180 / pi`. Ohne Position eröffnen Schluss höchstens am Unterband, `0 < SMI-Winkel < SmiAngleThreshold` und `0 < Histogramm-Winkel < MacdAngleThreshold` Long. Schluss mindestens am Oberband schließt vollständig. Alle Fenster und Vorwerte müssen bereit sein. Der MACD-Winkel nutzt rohe Preisänderungen und hängt von Preiseinheiten ab. Standardkerzen sind einstündig; es gibt keinen Schutzstopp.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `SmiLength` | `14` |
| `SmiSignalLength` | `3` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `SmiAngleThreshold` | `60` |
| `MacdAngleThreshold` | `50` |
| `CandleType` | `01:00:00` |
