# Bitcoin Leverage Sentiment
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt Kreuzungen des Z-Scores veröffentlichter Bitcoin-Long/Short-Positionsverhältnisse. `RatioHistoryFile` muss eine echte UTF-8-CSV mit Kopfzeile `Time,LongShortRatio` sein. Veröffentlichungszeiten müssen streng aufsteigend und UTC sein, Verhältnisse positive Dezimalzahlen mit Punkt. Der leere Standardpfad muss vor dem Start gesetzt werden. Kurskerzen ersetzen keine Stimmungsdaten.

Jede abgeschlossene Kurskerze verarbeitet nur bis zu ihrem Schluss veröffentlichte Beobachtungen. Zukünftige Zeilen bleiben unverfügbar; verarbeitete Zeilen lösen nicht erneut aus. Mittelwert und Populationsabweichung über `ZLength` Beobachtungen schließen die aktuelle Veröffentlichung ein. Ohne vollständiges Fenster oder bei Abweichung null erfolgt kein Signal.

Aufwärtskreuzen von `LongEntry` setzt `+Volume`, Abwärtskreuzen von `ShortEntry` setzt `−Volume`. Long schließt beim Abwärtskreuzen von `LongExit`, Short beim Aufwärtskreuzen von `ShortExit`. `TradeDirection = null` erlaubt beide Seiten, `Buy` nur Long, `Sell` nur Short. Ein verbotener Gegeneinstieg darf eine vorhandene Position schließen, aber keine verbotene Position eröffnen. Gehandelt wird die volle Differenz zur ausgeführten Position. Es gibt keine Schutzstopps.

Werden innerhalb einer Kurskerze mehrere Verhältnisse verfügbar, gehen alle ins Fenster ein; der endgültige Z-Score wird mit dem der vorherigen Kurskerze verglichen. Zwischenveröffentlichungen löschen keine beim Schluss weiterhin gültige Kreuzung.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `RatioHistoryFile` | `""` |
| `ZLength` | `252` |
| `LongEntry` | `1` |
| `LongExit` | `-1.618` |
| `ShortEntry` | `-1.618` |
| `ShortExit` | `1` |
| `TradeDirection` | `null` |
| `CandleType` | `1.00:00:00` |
