# Estrategia de Marco de Gradiente de Color

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Calcula un gradiente RSI de rojo a verde y negocia cruces estrictos de RSI por 50. GradientColor publica el ARGB actual; CalculateGradient transforma RSI en [0,100].

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
RSI = Wilder_RSI(close, RsiLength)
cross_up(RSI, 50) -> target = +Volume
cross_down(RSI, 50) -> target = -Volume
green = floor(255 * RSI / 100); red = 255 - green
GradientColor = ARGB(255, red, green, 0)
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `RsiLength` | `14` |
| `CandleType` | `00:01:00` |
