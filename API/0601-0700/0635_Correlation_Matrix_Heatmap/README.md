# Correlation Matrix Heatmap Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Computes and logs correlations between one to seven selected instruments after smoothing their closes. GetCorrelation and GetTimeCorrelation expose the matrix and UTC-time correlations from synchronized samples. This module creates no trading orders.

## Calculation and execution rules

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

Only new finished candles update results. Unfinished, duplicate and older inputs leave state unchanged. C# and Python implement the same calculations. The module registers no trading orders.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `Securities` | `[]` |
| `SmoothingLength` | `5` |
| `CorrelationLength` | `20` |
| `CandleType` | `00:01:00` |
