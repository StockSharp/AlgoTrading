# Estrategia Chandelier Exit con Filtro de 200 EMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia utiliza los niveles Chandelier Exit basados en ATR para determinar la dirección del mercado. Las operaciones se realizan solo cuando el precio cruza el nivel de dirección y se alinea con el filtro de tendencia de la EMA de 200 períodos.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
ATR = Wilder_ATR(AtrPeriod)
long_raw = highest(close if IsCloseExtremums else high, AtrPeriod) - AtrMultiplier * ATR
short_raw = lowest(close if IsCloseExtremums else low, AtrPeriod) + AtrMultiplier * ATR
long_stop = max(long_raw, previous_long_stop) if previous_close > previous_long_stop else long_raw
short_stop = min(short_raw, previous_short_stop) if previous_close < previous_short_stop else short_raw
close > previous_short_stop -> direction = +1
else close < previous_long_stop -> direction = -1
direction_flip -> target = +Volume if direction > 0 && close > EMA(close, EmaLength)
    else -Volume if direction < 0 && close < EMA(close, EmaLength) else 0
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `AtrPeriod` | `22` |
| `AtrMultiplier` | `3` |
| `IsCloseExtremums` | `true` |
| `EmaLength` | `200` |
| `CandleType` | `00:01:00` |
