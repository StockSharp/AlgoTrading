# Bollinger Band Touch with SMI and MACD Angle Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia solo compra, usando bandas Bollinger con la vela actual y ángulos del SMI real y del histograma MACD. En `SmiLength`, `D = close − (máximo high + mínimo low) / 2`, `R = máximo high − mínimo low`. Ambos se suavizan dos veces con EMA de `SmiSignalLength`; SMI es `200 × D suavizado / R suavizado`, o cero si el rango es cero. El histograma MACD es `EMA(MacdFast) − EMA(MacdSlow)` menos su `EMA(MacdSignal)`.

Cada ángulo es `atan(actual − anterior) × 180 / pi`. Desde cero, cierre igual o bajo banda inferior, `0 < ángulo SMI < SmiAngleThreshold` y `0 < ángulo histograma < MacdAngleThreshold` compran. Cierre igual o sobre banda superior cierra todo. Todas las ventanas y valores previos deben estar listos. El ángulo MACD usa diferencias de precio sin normalizar y depende de sus unidades. Las velas predeterminadas son de una hora; no hay stop protector.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `SmiLength` | `14` |
| `SmiSignalLength` | `3` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `SmiAngleThreshold` | `60` |
| `MacdAngleThreshold` | `50` |
| `CandleType` | `01:00:00` |
