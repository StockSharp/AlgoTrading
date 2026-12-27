# Bjorgum Double Tap
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt bestätigte Doppelböden und Doppeltops. Ein strikter Pivot benötigt beidseits `PivotLength` abgeschlossene Kerzen. Nur bestätigte alternierende Tief–Hoch–Tief- oder Hoch–Tief–Hoch-Dreiergruppen zählen; aufeinanderfolgende gleichartige Pivots behalten den extremeren Wert.

Der mittlere Pivot bildet die Nackenlinie. Die Außenkante ist das tiefere Tief oder höhere Hoch; die Musterhöhe ist deren Abstand zur Nackenlinie. Die beiden Böden oder Tops dürfen sich höchstens um `PivotTolerancePercent` Prozent dieser Höhe unterscheiden. Der fertige Schluss muss nach Bestätigung die Nackenlinie strikt aufwärts beim Boden oder abwärts beim Top kreuzen. Jedes Muster erlaubt einen Einstieg ohne Position mit Ziel `±Volume`.

Mit `direction = +1` für Long und `−1` für Short werden `stop = edge + direction × height × StopLossFib / 100` und `target = neckline + direction × height × TargetFib / 100` fixiert. Stopp-Retracement null legt den Stopp an die Außenkante. Liegt der Einstiegsschluss bereits jenseits von Ziel oder Stopp, entfällt der Einstieg. Erreicht ein fertiger Schluss einen Wert, schließt die gesamte tatsächliche Restposition. Es sind feste Schlusskurswerte, keine Intrabar-Orders.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `PivotLength` | `50` |
| `PivotTolerancePercent` | `15` |
| `TargetFib` | `100` |
| `StopLossFib` | `0` |
| `CandleType` | `00:01:00` |
