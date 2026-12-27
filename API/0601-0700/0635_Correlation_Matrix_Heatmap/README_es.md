# Estrategia de Mapa de Calor de Matriz de Correlación

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Calcula y registra correlaciones de uno a siete instrumentos tras suavizar sus cierres. GetCorrelation y GetTimeCorrelation publican la matriz y las correlaciones con tiempo UTC de muestras sincronizadas. No crea órdenes.

## Reglas de cálculo y ejecución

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

Solo velas nuevas terminadas actualizan resultados. Entradas incompletas, repetidas o anteriores conservan el estado. C# y Python calculan igual; el módulo no registra órdenes de negociación.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `Securities` | `[]` |
| `SmoothingLength` | `5` |
| `CorrelationLength` | `20` |
| `CandleType` | `00:01:00` |
