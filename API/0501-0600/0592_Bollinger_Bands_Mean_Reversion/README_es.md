# Bollinger Bands Mean Reversion Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Compra retrocesos para reversión a la media y solo mantiene largos. Bandas Bollinger: `SMA(close, BollingerLength) ± BollingerMultiplier × desviación estándar poblacional(close, BollingerLength)`, incluida la vela actual. Formada la ventana, cierre estrictamente bajo banda inferior abre `Volume` desde cero.

Cierre estrictamente sobre banda superior cierra todo el largo realmente ejecutado. Igualar una banda no genera señal. No hay cruce EMA, entrada corta, salida por banda media ni stop protector. Todas las entradas y salidas son a mercado tras terminar la vela.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
