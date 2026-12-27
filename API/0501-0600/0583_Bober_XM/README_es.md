# Bober XM Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

El centro Keltner es `EMA(close, EmaPeriod)` y los límites `center ± KeltnerMultiplier × WilderATR(AtrPeriod)`. Deben estar formadas todas las ventanas, incluido ADX de Wilder de dos etapas. Con ADX estrictamente sobre `AdxThreshold`, un cierre sobre canal superior y `WMA(WmaPeriod)` fija `+Volume`; bajo canal inferior y WMA fija `−Volume`.

OBV suma volumen al subir el cierre, resta al bajar y se mantiene al empatar. Su SMA de `ObvMaPeriod` incluye el valor actual. Mientras ADX supera el umbral, cierra todo el largo con OBV bajo su media y todo el corto con OBV sobre ella. Estas salidas tienen prioridad sobre otra dirección. `StopLossPercent` nativo usa ejecuciones reales de entrada y salida de mercado; cero desactiva el stop.

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `10` |
| `KeltnerMultiplier` | `1.5` |
| `WmaPeriod` | `15` |
| `ObvMaPeriod` | `22` |
| `AdxPeriod` | `60` |
| `AdxThreshold` | `35` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:05:00` |
