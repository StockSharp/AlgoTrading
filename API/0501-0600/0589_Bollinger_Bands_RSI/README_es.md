# Bollinger Bands + RSI Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Solo compra, combinando bandas Bollinger que incluyen la vela actual (`SMA(close, BollingerLength) ± BollingerMultiplier × desviación estándar poblacional`) y RSI de Wilder de `RsiLength`. Desde cero, cierre estrictamente bajo banda inferior y RSI bajo `Oversold` compra `Volume`.

Cierra toda la posición cuando RSI cruza hacia arriba `RsiExitLevel` (anterior igual o inferior, actual estrictamente superior), o cierre supera la banda superior y RSI supera `Overbought`. No abre cortos ni tiene stop protector. Los umbrales RSI antes sin especificar se fijan explícitamente en 30/70 y nivel de salida 50, todos configurables. Las señales emiten órdenes de mercado tras terminar la vela.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `Oversold` | `30` |
| `Overbought` | `70` |
| `RsiExitLevel` | `50` |
| `CandleType` | `00:01:00` |
