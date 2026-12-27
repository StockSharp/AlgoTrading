# Bitcoin Momentum
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia de impulso solo larga con EMA de intervalos superiores terminados. El intervalo superior debe ser múltiplo entero del base. Solo cuentan intervalos UTC con todas sus velas y el límite de cierre; los de siete días empiezan el lunes. Por defecto necesita 20 semanas completas, por lo que un mes de archivo no permite probar entradas predeterminadas.

Para entrar deben estar formados EMA, ATR y ventana de máximos, el cierre base terminado debe superar la EMA superior y su apertura estar dentro del rango UTC inclusivo. La cautela se define como vela base bajista **y** ATR creciente respecto al valor formado anterior. Impide entrar. Sin posición, el objetivo es `+Volume`.

El trailing inicial es `highest(high, TrailStopLookback) − ATR × TrailStopMultiplier`. Primero se verifica el nivel de la vela anterior; después solo puede subir mediante `max(previousTrail, newLevel)`. Nunca se afloja. Cierra toda la posición real con cierre terminado igual o inferior al trailing, bajo la EMA superior terminada o después de `EndTime`. Son salidas por cierre, no stops nativos intravela.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1.00:00:00` |
| `HigherCandleType` | `7.00:00:00` |
| `EmaLength` | `20` |
| `AtrLength` | `5` |
| `TrailStopLookback` | `7` |
| `TrailStopMultiplier` | `0.2` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `EndTime` | `2099-01-01T00:00:00Z` |
