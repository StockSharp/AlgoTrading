# Estrategia de Patrones de Gráfico

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia detecta canales ascendentes y descendentes simples basados en máximos y mínimos consecutivos de velas. Compra cuando una vela forma un máximo más alto y un mínimo más alto, y vende cuando aparece un máximo más bajo y un mínimo más bajo.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
high > previous_high && low > previous_low -> target = +Volume
high < previous_high && low < previous_low -> target = -Volume
otherwise -> hold_actual_position
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `00:01:00` |
