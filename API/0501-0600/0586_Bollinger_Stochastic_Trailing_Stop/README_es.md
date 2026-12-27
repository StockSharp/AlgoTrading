# Bollinger and Stochastic Trailing Stop Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La entrada combina bandas Bollinger que incluyen la vela actual (`SMA(close) ± BollingerMultiplier × desviación estándar poblacional`) y %K estocástico. %K bruto es `100 × (close − mínimo low) / (máximo high − mínimo low)` en `StochasticLength`; un rango plano da 50. Su SMA de `StochasticSmoothing` es la señal. Desde cero, cierre bajo banda inferior y %K bajo `Oversold` compra; sobre banda superior y %K sobre `Overbought` vende en corto.

El stop inicial parte del precio medio realmente ejecutado menos/más `AtrMultiplier × WilderATR(AtrLength)` capturado al entrar. Cada vela posterior terminada compara primero su cierre con el stop anterior. Después, el mejor cierre desde la entrada y el ATR actual solo pueden estrecharlo. La salida cierra toda la posición real a mercado tras finalizar la vela. No hay ejecución intravela ni reversión directa de una posición abierta.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `StochasticLength` | `14` |
| `StochasticSmoothing` | `3` |
| `Oversold` | `20` |
| `Overbought` | `80` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `CandleType` | `00:01:00` |
