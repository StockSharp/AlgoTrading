# Korrelationsmatrix-Heatmap-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Berechnet und protokolliert Korrelationen von ein bis sieben Instrumenten nach Glättung ihrer Schlusskurse. GetCorrelation und GetTimeCorrelation liefern Matrix und UTC-Zeitkorrelationen synchroner Stichproben. Das Modul erzeugt keine Handelsorders.

## Berechnungs- und Ausführungsregeln

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
smoothed[security] = SMA(own_finished_closes, SmoothingLength)
sample_only_when_every_selected_security_has_the_same_finished_UTC_open_time
GetCorrelation(i, j) = Pearson(last_CorrelationLength_common_smoothed_samples[i,j])
GetTimeCorrelation(i) = Pearson(actual_elapsed_UTC_seconds, common_smoothed_samples[i])
before_first_complete_formed_window -> null
partial_or_missing_new_timestamp -> keep_previous_snapshot
constant_column_in_current_window -> null
orders = none
```

Nur neue abgeschlossene Kerzen aktualisieren Ergebnisse. Unfertige, doppelte oder ältere Eingaben lassen den Zustand unverändert. C# und Python berechnen gleich; das Modul registriert keine Handelsorders.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `Securities` | `[]` |
| `SmoothingLength` | `5` |
| `CorrelationLength` | `20` |
| `CandleType` | `00:01:00` |
