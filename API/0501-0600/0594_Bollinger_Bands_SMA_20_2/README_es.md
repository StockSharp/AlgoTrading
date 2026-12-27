# Estrategia de Bollinger Bands SMA 20-2

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia utiliza Bollinger Bands construidas a partir de una media móvil simple de 20 períodos con un multiplicador de 2 desviaciones estándar. Va en largo cuando el precio cruza por encima de la banda inferior y en corto cuando el precio cruza por debajo de la banda superior. Las posiciones se revierten con señales opuestas sin stop losses explícitos.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
mean = SMA(close, BollingerLength)
sd = population_STD(close, BollingerLength)
lower = mean - BollingerMultiplier * sd
upper = mean + BollingerMultiplier * sd
cross_up(close, lower) -> target = +Volume
cross_down(close, upper) -> target = -Volume
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
