# Estrategia de Compra en Caída con Barras Consecutivas Por Encima/Debajo de EMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia compra después de varios cierres consecutivos por debajo de una media móvil y sale cuando el precio cierra por encima del máximo de la vela anterior.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
average = EMA(close, AverageLength) if IsEma else SMA(close, AverageLength)
below_count = below_count + 1 if close < average else 0
flat && below_count >= ConsecutiveBars -> target = +Volume
long && close > previous_high -> target = 0
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `AverageLength` | `20` |
| `ConsecutiveBars` | `3` |
| `IsEma` | `true` |
| `CandleType` | `00:01:00` |
