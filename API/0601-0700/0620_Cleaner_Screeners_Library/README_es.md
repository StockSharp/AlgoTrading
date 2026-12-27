# Biblioteca de Screeners Limpia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

El escáner evalúa RSI por cada instrumento seleccionado y publica dirección e intensidad. Admite de uno a siete instrumentos y no crea órdenes de negociación.

## Reglas de cálculo y ejecución

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
RSI[security] = Wilder_RSI(own_finished_closes, RsiLength)
GetSignal = Buy if RSI >= WeakThreshold
    else Sell if RSI <= 100 - WeakThreshold else null
IsStrong = RSI >= StrongThreshold || RSI <= 100 - StrongThreshold
orders = none
```

Solo velas nuevas terminadas actualizan resultados. Entradas incompletas, repetidas o anteriores conservan el estado. C# y Python calculan igual; el módulo no registra órdenes de negociación.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `RsiLength` | `14` |
| `StrongThreshold` | `70` |
| `WeakThreshold` | `60` |
| `Securities` | `[]` |
| `CandleType` | `00:01:00` |
