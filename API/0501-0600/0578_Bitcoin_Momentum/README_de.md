# Bitcoin Momentum
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Long-Momentumstrategie mit EMA aus abgeschlossenen höheren Intervallen. Das höhere Intervall muss ein ganzzahliges Vielfaches der Basis sein. UTC-Intervalle zählen nur mit allen Basiskerzen und Schlussgrenze; Siebentagesintervalle beginnen montags. Die Standardbildung benötigt 20 vollständige Wochen; ein Monatsarchiv kann Standardeinstiege daher nicht prüfen.

Der Einstieg verlangt vollständige EMA, ATR und Hochfenster, einen abgeschlossenen Basisschluss über der höheren EMA sowie eine Eröffnung im inklusiven UTC-Zeitraum. Vorsicht ist als fallende Basiskerze **und** gegenüber dem letzten vollständigen Wert steigende ATR definiert. Sie verhindert Einstiege. Ohne Position ist das Ziel `+Volume`.

Der erste Trailing-Wert ist `highest(high, TrailStopLookback) − ATR × TrailStopMultiplier`. Eine Position prüft zuerst den Wert der vorherigen Kerze; erst danach steigt der Stopp mit `max(previousTrail, newLevel)`. Er wird nie gelockert. Die gesamte tatsächliche Position schließt bei fertigem Schluss auf oder unter dem Trailing, unter der abgeschlossenen höheren EMA oder nach `EndTime`. Dies sind Schlusskursausstiege, keine nativen Intrabar-Stopps.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1.00:00:00` |
| `HigherCandleType` | `7.00:00:00` |
| `EmaLength` | `20` |
| `AtrLength` | `5` |
| `TrailStopLookback` | `7` |
| `TrailStopMultiplier` | `0.2` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `EndTime` | `2099-01-01T00:00:00Z` |
