# BullBear Volume Percentile TP
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Bull/Bear-Kraft ist `high + low − 2 × EMA(close)`. Nach Bildung der EMA verwendet ihr Z-Score Mittelwert und Populationsstandardabweichung über `ZLength` Werte einschließlich des aktuellen. Striktes Aufwärtskreuzen von `ZThreshold` setzt `+Volume`, Abwärtskreuzen von `−ZThreshold` setzt `−Volume`. Ein Gegeneinstieg kehrt die gesamte ausgeführte Position um. Long schließt beim Abwärtskreuzen der Null, Short beim Aufwärtskreuzen.

Preis- und Volumenperzentile sind inklusive Ränge `count(value ≤ current) / PercentileLength`. Beim Einstieg wird `factor = volume / SMA(volume) × (0.5 + volumeRank) × (0.5 + priceFactor)` festgehalten, mit `priceFactor = 1 − priceRank` für Long und `priceRank` für Short. Drei Abstände `ATR × factor × Target1/2/3` werden ebenfalls fixiert und vom gewichteten tatsächlichen Einstiegskurs abgetragen.

Die Ziele schließen kumulativ Drittel der Anfangsmenge; das dritte schließt vollständig. Restmengen werden auf den Mengenschritt abgerundet. Alle Fenster müssen vor dem Einstieg vollständig sein; Abweichung null oder unbrauchbares Volumen verhindern neue Einstiege. Bestehende Gewinnziele gelten ohne erneutes Kreuzen weiter. Entscheidungen verwenden abgeschlossene Schlusskurse; es gibt keinen separaten Stop-Loss.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `EmaLength` | `21` |
| `ZLength` | `252` |
| `ZThreshold` | `1.618` |
| `AtrLength` | `20` |
| `VolumeLength` | `100` |
| `PercentileLength` | `100` |
| `Target1` | `1.618` |
| `Target2` | `2.382` |
| `Target3` | `3.618` |
| `CandleType` | `00:01:00` |
