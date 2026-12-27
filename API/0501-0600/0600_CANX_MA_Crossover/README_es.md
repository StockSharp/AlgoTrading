# Estrategia de Cruce de MA CANX

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia opera cruces de EMA del precio mediano (HL2). Se abre una posición larga cuando la EMA rápida cruza por encima de la EMA lenta. Si el modo solo largo está desactivado, se abre una posición corta cuando la EMA rápida cruza por debajo de la EMA lenta. Un filtro de año de inicio impide operar antes del año especificado.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HL2 = (high + low) / 2
fast = EMA(HL2, FastEmaPeriod)
slow = EMA(HL2, FastEmaPeriod * Multiplier)
UTC_year < StartYear -> no_new_signal
cross_up(fast, slow) -> target = +Volume
cross_down(fast, slow) -> target = 0 if IsLongOnly else -Volume
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `FastEmaPeriod` | `12` |
| `Multiplier` | `3` |
| `IsLongOnly` | `true` |
| `StartYear` | `2000` |
| `CandleType` | `00:01:00` |
