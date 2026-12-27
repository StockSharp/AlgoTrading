# Bullish Divergence Short-Term Long Trade Finder
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Long-Strategie für Preis/RSI-Divergenzen. Wilder-RSI wird aus abgeschlossenen Basisschlusskursen und vollständigen UTC-Stunden berechnet. Das Basisintervall muss eine Stunde teilen. Bei fehlenden Basiskerzen wird die betreffende Stunde nicht übernommen; unvollständige Stunden liefern keinen RSI.

Ein striktes Tief benötigt `PivotLeft` vorherige Nachbarn und wird erst nach `PivotRight` Folgekerzen bestätigt. Die bullische Divergenz verlangt ein tieferes Preistief bei höherem Pivot-RSI, Abstand in `[MinPivotBars, MaxPivotBars]`, Pivot-RSI unter `RsiBullConditionMin`, Stunden-RSI unter `RsiHourEntryThreshold` und einen Bestätigungsschluss unter dem vorherigen Pivottief. `Volume` wird nur ohne Position gekauft.

Die tatsächliche Long-Position wird vollständig geschlossen, wenn der Basis-RSI `SellWhenRsi` übersteigt oder ein höheres Preishoch mit niedrigerem RSI im gleichen Abstandsbereich bestätigt ist. `StartProtection` löst zusätzlich einen Marktausstieg `StopLossPercent` unter dem ausgeführten Einstieg aus; null deaktiviert den Stopp. Pivotentscheidungen verwenden Bestätigungswissen und verlegen keinen Handel rückwirkend zum Extrem.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `RsiLength` | `14` |
| `HourlyRsiLength` | `14` |
| `PivotLeft` | `2` |
| `PivotRight` | `2` |
| `MinPivotBars` | `5` |
| `MaxPivotBars` | `50` |
| `RsiBullConditionMin` | `40` |
| `RsiHourEntryThreshold` | `40` |
| `SellWhenRsi` | `70` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
