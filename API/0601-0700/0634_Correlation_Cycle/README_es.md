# Estrategia de Ciclo de Correlación

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia implementa los conceptos de Ciclo de Correlación, Ángulo de Correlación y Estado del Mercado de John Ehlers. Calcula la correlación entre el precio y los componentes seno/coseno para obtener un ángulo de correlación. Cuando el ángulo es estable y está por encima de cero, la estrategia entra en una posición larga. Cuando el ángulo es estable y está por debajo de cero, entra en una posición corta.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
x[k] = close[k_bars_ago], k = 0 .. Period-1
real = Pearson(x[k], cos(2*pi*k/Period))
imaginary = Pearson(x[k], -sin(2*pi*k/Period))
angle = atan2(-imaginary, real) * 180/pi
if angle < previous_angle && previous_angle - angle < 270: angle = previous_angle
stable = abs(angle - previous_angle) < MarketStateThreshold
target = +Volume if stable && angle > 0 else -Volume if stable && angle < 0 else 0
undefined_correlation -> no_signal
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `Period` | `20` |
| `MarketStateThreshold` | `9` |
| `CandleType` | `00:01:00` |
